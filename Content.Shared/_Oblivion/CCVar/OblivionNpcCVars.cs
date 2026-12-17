// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared._Oblivion.CCVar;

/// <summary>
/// CVars da Oblivion para o sono dos NPCs longe dos jogadores.
/// </summary>
[CVarDefs]
public sealed class OblivionNpcCVars
{
    /// <summary>
    /// Põe para dormir os NPCs que não têm nenhum jogador (vivo ou fantasma) por perto.
    /// NPC dormindo não planeja, não anda e não gasta CPU. Acorda quando alguém chega
    /// perto ou quando leva dano de alguém.
    /// </summary>
    public static readonly CVarDef<bool> ProximitySleepEnabled =
        CVarDef.Create("oblivion.npc_proximity_sleep", true, CVar.SERVERONLY);

    /// <summary>
    /// Distância, em tiles, em que um jogador acorda um NPC dormindo.
    /// Fica acima da área visível na tela para o jogador nunca ver um mob parado.
    /// </summary>
    public static readonly CVarDef<float> ProximityWakeRange =
        CVarDef.Create("oblivion.npc_proximity_wake_range", 30f, CVar.SERVERONLY);

    /// <summary>
    /// Distância, em tiles, a partir da qual um NPC acordado vai dormir.
    /// Maior que a de acordar para o NPC não ficar alternando na borda.
    /// </summary>
    public static readonly CVarDef<float> ProximitySleepRange =
        CVarDef.Create("oblivion.npc_proximity_sleep_range", 40f, CVar.SERVERONLY);

    /// <summary>
    /// De quantos em quantos segundos a distância dos NPCs é verificada.
    /// </summary>
    public static readonly CVarDef<float> ProximityCheckInterval =
        CVarDef.Create("oblivion.npc_proximity_interval", 1f, CVar.SERVERONLY);
}
