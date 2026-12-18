// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Linq;
using System.Text;
using Content.Shared._Oblivion.Performance;

namespace Content.Server._Oblivion.Performance;

/// <summary>
/// Acumula as amostras de uma gravação do monitor e monta o relatório em Markdown.
/// Guarda só somas, picos e uma linha da linha do tempo a cada 30 s, então a memória
/// não cresce com a duração.
/// </summary>
public sealed class PerfRecording
{
    private static readonly TimeSpan TimelineStep = TimeSpan.FromSeconds(30);
    private const int ReportSystems = 30;

    public readonly DateTime StartedUtc;
    public readonly TimeSpan StartedReal;
    public readonly TimeSpan Duration;
    public readonly string StartedBy;
    public readonly int? RoundId;

    private int _samples;
    private int _timedSamples;
    private int _targetTickRate;

    private double _tpsSum;
    private float _tpsMin = float.MaxValue;
    private int _lowTpsSamples;

    private double _systemsSum;
    private double _systemsMax;
    private readonly Dictionary<string, (double Sum, double Max)> _systems = new();

    private long _entitiesSum;
    private int _entitiesMax;
    private long _awakeSum;
    private int _awakeMax;
    private long _npcsSum;
    private int _npcsMax;
    private int _playersMax;
    private long _memoryMax;
    private int _gen0, _gen1, _gen2;

    private readonly List<string> _timeline = new();
    private TimeSpan _nextTimeline;
    private int _windowSamples;
    private double _windowTps;
    private double _windowSystems;
    private double _windowSystemsMax;

    private PerfMonitorEuiState? _last;

    public PerfRecording(DateTime startedUtc, TimeSpan startedReal, TimeSpan duration, string startedBy, int? roundId)
    {
        StartedUtc = startedUtc;
        StartedReal = startedReal;
        Duration = duration;
        StartedBy = startedBy;
        RoundId = roundId;
        _nextTimeline = TimelineStep;
    }

    /// <param name="state">A amostra, como vai para a janela.</param>
    /// <param name="allSystems">Todos os sistemas da amostra, não só os do topo.</param>
    /// <param name="elapsed">Tempo real desde o início da gravação.</param>
    public void Add(PerfMonitorEuiState state, List<PerfSystemEntry> allSystems, TimeSpan elapsed)
    {
        _samples++;
        _last = state;
        _targetTickRate = state.TargetTickRate;

        _tpsSum += state.TicksPerSecond;
        _tpsMin = Math.Min(_tpsMin, state.TicksPerSecond);
        if (state.TicksPerSecond < state.TargetTickRate * 0.9f)
            _lowTpsSamples++;

        if (state.HasSystemTimings)
        {
            _timedSamples++;
            _systemsSum += state.SystemsMsPerTick;
            _systemsMax = Math.Max(_systemsMax, state.SystemsMsPerTick);

            foreach (var sys in allSystems)
            {
                var (sum, max) = _systems.GetValueOrDefault(sys.Name);
                _systems[sys.Name] = (sum + sys.MsPerTick, Math.Max(max, sys.MsPerTick));
            }
        }

        _entitiesSum += state.Entities;
        _entitiesMax = Math.Max(_entitiesMax, state.Entities);
        _awakeSum += state.AwakeBodies;
        _awakeMax = Math.Max(_awakeMax, state.AwakeBodies);
        _npcsSum += state.ActiveNpcs;
        _npcsMax = Math.Max(_npcsMax, state.ActiveNpcs);
        _playersMax = Math.Max(_playersMax, state.Players);
        _memoryMax = Math.Max(_memoryMax, state.ManagedMemoryBytes);
        _gen0 += state.Gen0Collections;
        _gen1 += state.Gen1Collections;
        _gen2 += state.Gen2Collections;

        _windowSamples++;
        _windowTps += state.TicksPerSecond;
        _windowSystems += state.SystemsMsPerTick;
        _windowSystemsMax = Math.Max(_windowSystemsMax, state.SystemsMsPerTick);

        if (elapsed >= _nextTimeline)
        {
            _timeline.Add(Row(
                Clock(elapsed),
                F(_windowTps / _windowSamples, 1),
                F(_windowSystems / _windowSamples, 2),
                F(_windowSystemsMax, 2),
                state.Entities.ToString(),
                state.AwakeBodies.ToString(),
                state.ActiveNpcs.ToString(),
                state.Players.ToString()));

            _nextTimeline += TimelineStep;
            _windowSamples = 0;
            _windowTps = 0;
            _windowSystems = 0;
            _windowSystemsMax = 0;
        }
    }

    public string BuildReport(DateTime endedUtc, TimeSpan elapsed)
    {
        var sb = new StringBuilder();
        var budget = _targetTickRate > 0 ? 1000.0 / _targetTickRate : 0;

        sb.AppendLine("# Relatório de desempenho do servidor");
        sb.AppendLine();
        sb.AppendLine($"- Início: {StartedUtc:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"- Fim: {endedUtc:yyyy-MM-dd HH:mm:ss} UTC");
        sb.AppendLine($"- Duração: {Clock(elapsed)} (pedida: {Clock(Duration)})");
        sb.AppendLine($"- Iniciada por: {StartedBy}");
        if (RoundId is { } round)
            sb.AppendLine($"- Rodada: {round}");
        sb.AppendLine($"- Amostras: {_samples} (uma a cada 2 s)");
        sb.AppendLine($"- Jogadores (máximo): {_playersMax}");

        if (_samples == 0)
        {
            sb.AppendLine();
            sb.AppendLine("Nenhuma amostra coletada. O jogo não rodou durante a gravação: servidor vazio com `game.auto_pause_empty` ligado (pausa automática) ou gravação curta demais.");
            return sb.ToString();
        }

        sb.AppendLine();
        sb.AppendLine("## Resumo");
        sb.AppendLine();
        sb.AppendLine(Row("Medida", "Média", "Pior / máximo"));
        sb.AppendLine(Row("---", "---", "---"));
        sb.AppendLine(Row($"Ticks por segundo (alvo {_targetTickRate})", F(_tpsSum / _samples, 1), F(_tpsMin, 1)));
        sb.AppendLine(Row("Amostras abaixo de 90% do alvo", "-", $"{_lowTpsSamples} de {_samples}"));
        if (_timedSamples > 0)
        {
            var avg = _systemsSum / _timedSamples;
            sb.AppendLine(Row($"Sistemas, ms por tick (orçamento {F(budget, 1)} ms)",
                $"{F(avg, 2)} ({F(avg / budget * 100, 0)}%)",
                $"{F(_systemsMax, 2)} ({F(_systemsMax / budget * 100, 0)}%)"));
        }

        sb.AppendLine(Row("Entidades", (_entitiesSum / _samples).ToString(), _entitiesMax.ToString()));
        sb.AppendLine(Row("Corpos físicos acordados", (_awakeSum / _samples).ToString(), _awakeMax.ToString()));
        sb.AppendLine(Row("NPCs ativos", (_npcsSum / _samples).ToString(), _npcsMax.ToString()));
        sb.AppendLine(Row("Memória gerenciada (MB)", "-", F(_memoryMax / (1024.0 * 1024.0), 0)));
        sb.AppendLine(Row("Coletas do GC (gen0 / gen1 / gen2)", "-", $"{_gen0} / {_gen1} / {_gen2}"));

        if (_timedSamples > 0)
        {
            sb.AppendLine();
            sb.AppendLine($"## Sistemas mais caros ({ReportSystems} primeiros pela média)");
            sb.AppendLine();
            sb.AppendLine(Row("Sistema", "Média ms/tick", "% do orçamento", "Pico ms/tick"));
            sb.AppendLine(Row("---", "---:", "---:", "---:"));
            foreach (var (name, (sum, max)) in _systems
                         .OrderByDescending(s => s.Value.Sum)
                         .Take(ReportSystems))
            {
                var avg = sum / _timedSamples;
                sb.AppendLine(Row(name, F(avg, 3), F(avg / budget * 100, 1), F(max, 3)));
            }
        }

        if (_timeline.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("## Linha do tempo (médias a cada 30 s)");
            sb.AppendLine();
            sb.AppendLine(Row("Tempo", "TPS", "Sistemas ms", "Pico ms", "Entidades", "Acordados", "NPCs", "Jogadores"));
            sb.AppendLine(Row("---", "---:", "---:", "---:", "---:", "---:", "---:", "---:"));
            foreach (var line in _timeline)
            {
                sb.AppendLine(line);
            }
        }

        if (_last != null)
        {
            sb.AppendLine();
            sb.AppendLine("## Entidades por mapa (fim da gravação)");
            sb.AppendLine();
            sb.AppendLine(Row("Mapa", "Entidades"));
            sb.AppendLine(Row("---", "---:"));
            foreach (var map in _last.Maps)
            {
                sb.AppendLine(Row(map.Name, map.Count.ToString()));
            }

            sb.AppendLine();
            sb.AppendLine("## Protótipos com mais entidades (fim da gravação)");
            sb.AppendLine();
            sb.AppendLine(Row("Protótipo", "Entidades"));
            sb.AppendLine(Row("---", "---:"));
            foreach (var proto in _last.Prototypes)
            {
                sb.AppendLine(Row(proto.Name, proto.Count.ToString()));
            }
        }

        return sb.ToString();
    }

    private static string Row(params string[] cells)
    {
        return "| " + string.Join(" | ", cells.Select(c => c.Replace("|", "/"))) + " |";
    }

    private static string F(double value, int decimals)
    {
        return value.ToString("F" + decimals, CultureInfo.InvariantCulture);
    }

    private static string Clock(TimeSpan time)
    {
        return $"{(int) time.TotalMinutes:D2}:{time.Seconds:D2}";
    }
}
