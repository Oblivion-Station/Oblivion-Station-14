// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Configuration;

namespace Content.Shared._Oblivion.CCVar;

/// <summary>
/// CVars próprias da Oblivion.
/// </summary>
[CVarDefs]
public sealed class OblivionCCVars
{
    /// <summary>
    /// Idioma do jogo. Vale separadamente em cada lado: no cliente é o idioma do
    /// jogador (menus, HUD, janelas, nomes de entidades e textos previstos no
    /// cliente); no servidor é o idioma dos textos que o servidor gera (chat,
    /// popups, exame). Lido na inicialização: mudar exige reiniciar.
    /// Valores aceitos em <see cref="Content.Shared.Localizations.ContentLocalizationManager.SupportedCultures"/>.
    /// </summary>
    public static readonly CVarDef<string> Culture =
        CVarDef.Create("oblivion.culture", "pt-BR", CVar.ARCHIVE);

    /// <summary>
    /// Idioma em que o servidor monta os textos. O servidor preenche na
    /// inicialização a partir de <see cref="Culture"/> e replica para os clientes,
    /// que comparam com o próprio idioma (ex.: deduplicar popups previstos).
    /// Não é para configurar à mão.
    /// </summary>
    public static readonly CVarDef<string> ServerCulture =
        CVarDef.Create("oblivion.server_culture", "pt-BR", CVar.REPLICATED | CVar.SERVER);
}
