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
