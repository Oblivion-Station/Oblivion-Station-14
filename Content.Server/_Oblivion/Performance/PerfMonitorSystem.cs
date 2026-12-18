// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.GameTicking;
using Content.Shared._Oblivion.Performance;
using Content.Shared.NPC;
using Prometheus;
using Robust.Server.Player;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Junta as medidas de desempenho do servidor para o monitor de admin (comando perfmonitor).
/// Só trabalha enquanto alguém está com o monitor aberto ou há uma gravação de relatório.
/// </summary>
/// <remarks>
/// O tempo por sistema vem do histograma que o EntitySystemManager do engine já mantém
/// (robust_entity_systems_update_usage). O engine só alimenta esse histograma com
/// MetricsEnabled ligado, então o monitor liga ao abrir e, ao fechar, volta ao valor da cvar
/// metrics.enabled, que é quem controla essa propriedade no MetricsManager do engine.
/// </remarks>
public sealed partial class PerfMonitorSystem : EntitySystem
{
    [Dependency] private IEntitySystemManager _systems = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IResourceManager _res = default!;

    /// <summary>
    /// O mesmo histograma do engine: o prometheus-net devolve a instância já registrada com esse nome.
    /// Nome, ajuda, rótulos e buckets iguais aos do EntitySystemManager.
    /// </summary>
    private static readonly Histogram SystemUsage = Metrics.CreateHistogram(
        "robust_entity_systems_update_usage",
        "Amount of time spent processing each entity system",
        new HistogramConfiguration
        {
            LabelNames = new[] { "system" },
            Buckets = Histogram.ExponentialBuckets(0.000_001, 1.5, 25),
        });

    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);
    private const int MaxSystems = 30;
    private const int MaxPrototypes = 25;

    /// <summary>Limite de uma gravação, para ninguém esquecer o monitor ligado por dias.</summary>
    public const int MaxRecordingMinutes = 120;

    public static readonly ResPath ReportsDir = new("/perf-reports");

    private readonly List<OblivionPerfMonitorEui> _open = new();
    private readonly Dictionary<string, double> _lastSums = new();

    private TimeSpan _lastRealTime;
    private GameTick _lastTick;
    private int _lastGen0, _lastGen1, _lastGen2;
    private bool _hasBaseline;
    private bool _active;
    private PerfRecording? _recording;

    public PerfMonitorEuiState LastState { get; private set; } = new();

    public bool IsRecording => _recording != null;

    public void Register(OblivionPerfMonitorEui eui)
    {
        _open.Add(eui);
        UpdateActive();
    }

    public void Unregister(OblivionPerfMonitorEui eui)
    {
        _open.Remove(eui);
        UpdateActive();
    }

    /// <summary>
    /// Começa a gravar. Falso se já houver uma gravação.
    /// </summary>
    public bool StartRecording(int minutes, string startedBy)
    {
        if (_recording != null)
            return false;

        minutes = Math.Clamp(minutes, 1, MaxRecordingMinutes);
        _recording = new PerfRecording(DateTime.UtcNow, _timing.RealTime, TimeSpan.FromMinutes(minutes),
            startedBy, ServerGameTicker.GetRoundId(_systems));
        Log.Info($"Gravação de desempenho iniciada por {startedBy}, {minutes} min.");
        UpdateActive();
        return true;
    }

    /// <summary>
    /// Encerra a gravação agora e salva o relatório. Devolve o caminho do arquivo, ou null se não havia gravação.
    /// </summary>
    public ResPath? StopRecording()
    {
        if (_recording is not { } recording)
            return null;

        _recording = null;
        var elapsed = _timing.RealTime - recording.StartedReal;
        var text = recording.BuildReport(DateTime.UtcNow, elapsed);
        var path = ReportsDir / $"perf-{recording.StartedUtc:yyyy-MM-dd_HH-mm-ss}.md";

        try
        {
            _res.UserData.CreateDir(ReportsDir);
            using var writer = _res.UserData.OpenWriteText(path);
            writer.Write(text);
        }
        catch (Exception e)
        {
            Log.Error($"Não consegui salvar o relatório de desempenho em {path}: {e}");
        }

        Log.Info($"Relatório de desempenho salvo em {path}.");
        foreach (var eui in _open)
        {
            eui.SendReport(path.Filename, text);
        }

        UpdateActive();
        return path;
    }

    /// <summary>
    /// Relatórios salvos na pasta de dados do servidor, do mais novo para o mais antigo.
    /// </summary>
    public List<string> ListReports()
    {
        if (!_res.UserData.IsDir(ReportsDir))
            return new List<string>();

        return _res.UserData.DirectoryEntries(ReportsDir)
            .Where(f => f.EndsWith(".md"))
            .OrderByDescending(f => f)
            .ToList();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        if (_recording != null)
            StopRecording();
        _open.Clear();
        if (_active)
            RestoreMetrics();
        _active = false;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_active || _timing.RealTime - _lastRealTime < RefreshInterval)
            return;

        var (state, allSystems) = BuildState();

        if (_recording is { } recording)
        {
            var elapsed = _timing.RealTime - recording.StartedReal;
            recording.Add(state, allSystems, elapsed);
            state.Recording = true;
            state.RecordingElapsedSeconds = (float) elapsed.TotalSeconds;
            state.RecordingDurationSeconds = (float) recording.Duration.TotalSeconds;

            if (elapsed >= recording.Duration)
            {
                StopRecording();
                state.Recording = false;
            }
        }

        LastState = state;
        foreach (var eui in _open)
        {
            eui.StateDirty();
        }
    }

    /// <summary>
    /// Liga as medidas do engine quando o monitor passa a ter uso, e desliga quando deixa de ter.
    /// </summary>
    private void UpdateActive()
    {
        var active = _open.Count > 0 || _recording != null;
        if (active == _active)
            return;

        _active = active;
        if (active)
        {
            _systems.MetricsEnabled = true;
            _hasBaseline = false;
            TakeBaseline();
        }
        else
        {
            RestoreMetrics();
            _lastSums.Clear();
            LastState = new PerfMonitorEuiState();
        }
    }

    /// <summary>
    /// Volta ao que a cvar manda, mesmo que ela tenha mudado com o monitor aberto.
    /// </summary>
    private void RestoreMetrics()
    {
        _systems.MetricsEnabled = _cfg.GetCVar(CVars.MetricsEnabled);
    }

    private void TakeBaseline()
    {
        _lastRealTime = _timing.RealTime;
        _lastTick = _timing.CurTick;
        _lastGen0 = GC.CollectionCount(0);
        _lastGen1 = GC.CollectionCount(1);
        _lastGen2 = GC.CollectionCount(2);

        _lastSums.Clear();
        foreach (var labels in SystemUsage.GetAllLabelValues())
        {
            _lastSums[labels[0]] = SystemUsage.WithLabels(labels).Sum;
        }
    }

    private (PerfMonitorEuiState, List<PerfSystemEntry>) BuildState()
    {
        var state = new PerfMonitorEuiState();

        var realSeconds = (float) (_timing.RealTime - _lastRealTime).TotalSeconds;
        var ticks = Math.Max(1u, _timing.CurTick.Value - _lastTick.Value);
        state.TargetTickRate = _timing.TickRate;
        state.TicksPerSecond = realSeconds > 0 ? ticks / realSeconds : 0;
        state.WindowSeconds = ticks / (float) Math.Max(1, (int) _timing.TickRate);

        // Tempo por sistema: diferença da soma do histograma desde a leitura anterior.
        state.HasSystemTimings = _hasBaseline;
        var systems = new List<PerfSystemEntry>();
        foreach (var labels in SystemUsage.GetAllLabelValues())
        {
            var name = labels[0];
            var sum = SystemUsage.WithLabels(labels).Sum;
            var previous = _lastSums.GetValueOrDefault(name, sum);
            var msPerTick = (sum - previous) * 1000.0 / ticks;
            state.SystemsMsPerTick += msPerTick;
            if (msPerTick > 0)
                systems.Add(new PerfSystemEntry(name, msPerTick));
        }

        systems.Sort((a, b) => b.MsPerTick.CompareTo(a.MsPerTick));
        state.Systems = systems.Take(MaxSystems).ToList();

        // Contagens de entidades.
        state.Entities = EntityManager.EntityCount;
        state.ActiveNpcs = Count<ActiveNPCComponent>();
        state.Players = _players.PlayerCount;

        var awake = 0;
        var bodies = EntityQueryEnumerator<PhysicsComponent>();
        while (bodies.MoveNext(out var body))
        {
            if (body.Awake)
                awake++;
        }

        state.AwakeBodies = awake;

        var prototypes = new Dictionary<string, int>();
        var maps = new Dictionary<EntityUid, int>();
        var noMap = 0;
        var query = EntityQueryEnumerator<MetaDataComponent, TransformComponent>();
        while (query.MoveNext(out var meta, out var xform))
        {
            var id = meta.EntityPrototype?.ID ?? "-";
            prototypes[id] = prototypes.GetValueOrDefault(id) + 1;

            if (xform.MapUid is { } mapUid)
                maps[mapUid] = maps.GetValueOrDefault(mapUid) + 1;
            else
                noMap++;
        }

        state.Prototypes = prototypes
            .OrderByDescending(p => p.Value)
            .Take(MaxPrototypes)
            .Select(p => new PerfCountEntry(p.Key, p.Value))
            .ToList();

        state.Maps = maps
            .OrderByDescending(m => m.Value)
            .Select(m => new PerfCountEntry(MapLabel(m.Key), m.Value))
            .ToList();
        if (noMap > 0)
            state.Maps.Add(new PerfCountEntry("-", noMap));

        // Memória e coletas do GC desde a leitura anterior.
        state.ManagedMemoryBytes = GC.GetTotalMemory(false);
        state.Gen0Collections = GC.CollectionCount(0) - _lastGen0;
        state.Gen1Collections = GC.CollectionCount(1) - _lastGen1;
        state.Gen2Collections = GC.CollectionCount(2) - _lastGen2;

        TakeBaseline();
        _hasBaseline = true;
        return (state, systems);
    }

    private string MapLabel(EntityUid mapUid)
    {
        var meta = MetaData(mapUid);
        var paused = meta.EntityPaused ? " [paused]" : string.Empty;
        return $"{meta.EntityName} ({mapUid}){paused}";
    }
}
