// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Oblivion.Chat;

/// <summary>
/// Chaves de tradução de um emote de protótipo, enviadas junto da mensagem de chat. O servidor monta o texto no
/// idioma dele; o cliente usa as chaves para trocar a ação (e o balão) pelo texto no idioma do jogador.
/// Só emotes de protótipo têm chave: emote livre digitado pelo jogador segue como veio.
/// </summary>
[Serializable, NetSerializable]
public sealed class LocalizedEmote
{
    /// <summary>
    /// Chave da ação (ex.: chat-emote-msg-laugh), traduzida com o argumento "entity" = quem fez o emote.
    /// </summary>
    public string ActionLocId;

    /// <summary>
    /// A ação como o servidor montou, para achar e trocar o trecho na mensagem pronta.
    /// </summary>
    public string ServerAction;

    /// <summary>
    /// Chave do texto do balão (runechat), quando o emote usa um texto próprio para o balão.
    /// </summary>
    public string? BubbleLocId;

    public LocalizedEmote(string actionLocId, string serverAction, string? bubbleLocId)
    {
        ActionLocId = actionLocId;
        ServerAction = serverAction;
        BubbleLocId = bubbleLocId;
    }
}
