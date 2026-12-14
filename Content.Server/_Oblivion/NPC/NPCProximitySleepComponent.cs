// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Oblivion.NPC;

/// <summary>
/// Estado do sono por distância de um NPC. Adicionado pelo
/// <see cref="NPCProximitySleepSystem"/> na primeira vez que ele põe o NPC para dormir.
/// </summary>
[RegisterComponent, Access(typeof(NPCProximitySleepSystem))]
public sealed partial class NPCProximitySleepComponent : Component
{
    /// <summary>
    /// O NPC está dormindo por causa deste sistema. Só acordamos NPCs que nós mesmos
    /// pusemos para dormir; os que dormem por outro motivo (morto, controlado por
    /// jogador, fase de chefe) ficam como estão.
    /// </summary>
    [ViewVariables]
    public bool Sleeping;

    /// <summary>
    /// Até quando o NPC fica acordado mesmo sem jogador por perto (depois de levar dano).
    /// </summary>
    [ViewVariables]
    public TimeSpan AwakeUntil;
}
