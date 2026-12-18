// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._Oblivion.Performance;

/// <summary>
/// Retrato do desempenho do servidor, enviado ao admin que abriu o monitor (comando perfmonitor).
/// </summary>
[Serializable, NetSerializable]
public sealed class PerfMonitorEuiState : EuiStateBase
{
    /// <summary>Segundos de jogo cobertos pelas medidas de tick.</summary>
    public float WindowSeconds;

    /// <summary>Ticks que o servidor realmente rodou por segundo real.</summary>
    public float TicksPerSecond;

    /// <summary>Ticks por segundo configurados (net.tickrate).</summary>
    public int TargetTickRate;

    /// <summary>Falso enquanto ainda não há duas leituras do histograma para comparar.</summary>
    public bool HasSystemTimings;

    /// <summary>Soma do tempo de todos os sistemas, em ms por tick.</summary>
    public double SystemsMsPerTick;

    /// <summary>Sistemas mais caros, do maior para o menor.</summary>
    public List<PerfSystemEntry> Systems = new();

    public int Entities;
    public int AwakeBodies;
    public int ActiveNpcs;
    public int Players;

    /// <summary>Protótipos com mais entidades.</summary>
    public List<PerfCountEntry> Prototypes = new();

    /// <summary>Entidades por mapa.</summary>
    public List<PerfCountEntry> Maps = new();

    public long ManagedMemoryBytes;
    public int Gen0Collections;
    public int Gen1Collections;
    public int Gen2Collections;

    /// <summary>Há uma gravação de relatório em andamento.</summary>
    public bool Recording;

    public float RecordingElapsedSeconds;
    public float RecordingDurationSeconds;
}

public static class PerfMonitorEuiMsg
{
    /// <summary>Cliente pede para gravar por alguns minutos e gerar um relatório no fim.</summary>
    [Serializable, NetSerializable]
    public sealed class StartRecording : EuiMessageBase
    {
        public int Minutes;

        public StartRecording(int minutes)
        {
            Minutes = minutes;
        }
    }

    /// <summary>Cliente pede para encerrar a gravação agora e gerar o relatório.</summary>
    [Serializable, NetSerializable]
    public sealed class StopRecording : EuiMessageBase
    {
    }

    /// <summary>Relatório pronto, enviado uma vez a quem está com o monitor aberto.</summary>
    [Serializable, NetSerializable]
    public sealed class Report : EuiMessageBase
    {
        public string FileName;
        public string Text;

        public Report(string fileName, string text)
        {
            FileName = fileName;
            Text = text;
        }
    }
}

[Serializable, NetSerializable]
public sealed class PerfSystemEntry
{
    public string Name = string.Empty;

    /// <summary>Tempo médio por tick, em ms.</summary>
    public double MsPerTick;

    public PerfSystemEntry(string name, double msPerTick)
    {
        Name = name;
        MsPerTick = msPerTick;
    }
}

[Serializable, NetSerializable]
public sealed class PerfCountEntry
{
    public string Name = string.Empty;
    public int Count;

    public PerfCountEntry(string name, int count)
    {
        Name = name;
        Count = count;
    }
}
