// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared._Oblivion.Performance;
using Content.Shared.NPC;
using Prometheus;
using Robust.Server.Player;
using Robust.Shared;
using Robust.Shared.Configuration;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Junta as medidas de desempenho do servidor para o monitor de admin (comando perfmonitor).
/// Só trabalha enquanto alguém está com o monitor aberto.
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

    private readonly List<OblivionPerfMonitorEui> _open = new();
    private readonly Dictionary<string, double> _lastSums = new();

    private TimeSpan _lastRealTime;
    private GameTick _lastTick;
    private int _lastGen0, _lastGen1, _lastGen2;
    private bool _hasBaseline;

    public PerfMonitorEuiState LastState { get; private set; } = new();

    public void Register(OblivionPerfMonitorEui eui)
    {
        if (_open.Count == 0)
        {
            _systems.MetricsEnabled = true;
            _hasBaseline = false;
            TakeBaseline();
        }

        _open.Add(eui);
    }

    public void Unregister(OblivionPerfMonitorEui eui)
    {
        if (!_open.Remove(eui) || _open.Count > 0)
            return;

        RestoreMetrics();
        _lastSums.Clear();
        LastState = new PerfMonitorEuiState();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        if (_open.Count > 0)
            RestoreMetrics();
        _open.Clear();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_open.Count == 0 || _timing.RealTime - _lastRealTime < RefreshInterval)
            return;

        LastState = BuildState();
        foreach (var eui in _open)
        {
            eui.StateDirty();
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

    private PerfMonitorEuiState BuildState()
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

        state.Systems = systems.OrderByDescending(s => s.MsPerTick).Take(MaxSystems).ToList();

        // Contagens de entidades.
        state.Entities = EntityManager.EntityCount;
        state.ActiveNpcs = EntityManager.Count<ActiveNPCComponent>();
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
        return state;
    }

    private string MapLabel(EntityUid mapUid)
    {
        var meta = MetaData(mapUid);
        var paused = meta.EntityPaused ? " [paused]" : string.Empty;
        return $"{meta.EntityName} ({mapUid}){paused}";
    }
}
