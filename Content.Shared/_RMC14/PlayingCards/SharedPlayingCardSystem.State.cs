// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Robust.Shared.GameStates;
using Robust.Shared.Player;
using Robust.Shared.Serialization;

namespace Content.Shared._RMC14.PlayingCards;

// Oblivion: estado de rede das cartas sem vazar informação escondida.
// Antes, todo cliente no PVS recebia a ordem inteira do baralho e o valor de
// cartas viradas para baixo ou na mão de outra pessoa; bastava um cliente
// modificado para ver tudo. Agora o baralho manda só a contagem, e carta e mão
// mandam o valor real só para quem já poderia vê-lo na tela.
public abstract partial class SharedPlayingCardSystem
{
    private void InitializeState()
    {
        SubscribeLocalEvent<PlayingCardComponent, ComponentGetState>(OnCardGetState);
        SubscribeLocalEvent<PlayingCardComponent, ComponentHandleState>(OnCardHandleState);
        SubscribeLocalEvent<PlayingCardHandComponent, ComponentGetState>(OnHandGetState);
        SubscribeLocalEvent<PlayingCardHandComponent, ComponentHandleState>(OnHandHandleState);
        SubscribeLocalEvent<PlayingCardDeckComponent, ComponentGetState>(OnDeckGetState);
        SubscribeLocalEvent<PlayingCardDeckComponent, ComponentHandleState>(OnDeckHandleState);

        // Quem segura muda quem pode ver: reenviar o estado.
        SubscribeLocalEvent<PlayingCardComponent, GotEquippedHandEvent>(OnCardHeldChanged);
        SubscribeLocalEvent<PlayingCardComponent, GotUnequippedHandEvent>(OnCardHeldChanged);
        SubscribeLocalEvent<PlayingCardHandComponent, GotEquippedHandEvent>(OnHandHeldChanged);
        SubscribeLocalEvent<PlayingCardHandComponent, GotUnequippedHandEvent>(OnHandHeldChanged);

        // Trocar de corpo muda quem é o "dono" das cartas seguradas; o engine só
        // reenvia componentes por sessão do próprio corpo, não dos itens nas mãos.
        SubscribeLocalEvent<HandsComponent, PlayerAttachedEvent>(OnHolderSessionChanged);
        SubscribeLocalEvent<HandsComponent, PlayerDetachedEvent>(OnHolderSessionChanged);
    }

    private void OnHolderSessionChanged<T>(Entity<HandsComponent> ent, ref T args)
    {
        if (!_net.IsServer)
            return;

        foreach (var held in _hands.EnumerateHeld((ent.Owner, ent.Comp)))
        {
            if (_cardQuery.TryComp(held, out var card))
                Dirty(held, card);
            else if (_handQuery.TryComp(held, out var hand))
                Dirty(held, hand);
        }
    }

    /// <summary>
    /// Mesma regra que o cliente usa para desenhar e o exame usa para descrever:
    /// virada para cima e não segurada por outra pessoa.
    /// </summary>
    public bool CanSeeFaces(EntityUid uid, bool faceUp, EntityUid? viewer)
    {
        if (!faceUp)
            return false;

        return !(_container.TryGetContainingContainer(uid, out var container) &&
                 container.Owner != viewer &&
                 _hands.IsHolding(container.Owner, uid));
    }

    private bool Reveals(EntityUid uid, bool faceUp, ICommonSession? player)
    {
        // Replays são vistos depois da rodada: podem mostrar tudo.
        return player == null || CanSeeFaces(uid, faceUp, player.AttachedEntity);
    }

    private void OnCardGetState(Entity<PlayingCardComponent> ent, ref ComponentGetState args)
    {
        var known = Reveals(ent, ent.Comp.FaceUp, args.Player);
        args.State = known
            ? new PlayingCardComponentState(ent.Comp.Suit, ent.Comp.Rank, ent.Comp.FaceUp, true)
            : new PlayingCardComponentState(CardSuit.Spades, CardRank.Ace, ent.Comp.FaceUp, false);
    }

    private void OnCardHandleState(Entity<PlayingCardComponent> ent, ref ComponentHandleState args)
    {
        if (args.Current is not PlayingCardComponentState state)
            return;

        ent.Comp.Suit = state.Suit;
        ent.Comp.Rank = state.Rank;
        ent.Comp.FaceUp = state.FaceUp;
        ent.Comp.Known = state.Known;
        OnCardStateApplied(ent);
    }

    private void OnHandGetState(Entity<PlayingCardHandComponent> ent, ref ComponentGetState args)
    {
        var known = Reveals(ent, ent.Comp.FaceUp, args.Player);
        var cards = known ? new List<int>(ent.Comp.Cards) : new List<int>(new int[ent.Comp.Cards.Count]);
        args.State = new PlayingCardHandComponentState(cards, ent.Comp.FaceUp, known);
    }

    private void OnHandHandleState(Entity<PlayingCardHandComponent> ent, ref ComponentHandleState args)
    {
        if (args.Current is not PlayingCardHandComponentState state)
            return;

        ent.Comp.Cards.Clear();
        ent.Comp.Cards.AddRange(state.Cards);
        ent.Comp.FaceUp = state.FaceUp;
        ent.Comp.Known = state.Known;
        OnHandStateApplied(ent);
    }

    private void OnDeckGetState(Entity<PlayingCardDeckComponent> ent, ref ComponentGetState args)
    {
        args.State = new PlayingCardDeckComponentState(ent.Comp.CardOrder.Count, ent.Comp.MaxCards);
    }

    private void OnDeckHandleState(Entity<PlayingCardDeckComponent> ent, ref ComponentHandleState args)
    {
        if (args.Current is not PlayingCardDeckComponentState state)
            return;

        // O cliente só conhece a quantidade; o valor das cartas fica no servidor.
        ent.Comp.CardOrder.Clear();
        ent.Comp.CardOrder.AddRange(new int[state.Count]);
        ent.Comp.MaxCards = state.MaxCards;
        OnDeckStateApplied(ent);
    }

    private void OnCardHeldChanged<T>(Entity<PlayingCardComponent> ent, ref T args)
    {
        if (_net.IsServer)
            Dirty(ent);
        else
            OnCardStateApplied(ent);
    }

    private void OnHandHeldChanged<T>(Entity<PlayingCardHandComponent> ent, ref T args)
    {
        if (_net.IsServer)
            Dirty(ent);
        else
            OnHandStateApplied(ent);
    }

    protected virtual void OnCardStateApplied(Entity<PlayingCardComponent> ent)
    {
    }

    protected virtual void OnHandStateApplied(Entity<PlayingCardHandComponent> ent)
    {
    }

    protected virtual void OnDeckStateApplied(Entity<PlayingCardDeckComponent> ent)
    {
    }
}

[Serializable, NetSerializable]
public sealed class PlayingCardComponentState(CardSuit suit, CardRank rank, bool faceUp, bool known) : ComponentState
{
    public readonly CardSuit Suit = suit;
    public readonly CardRank Rank = rank;
    public readonly bool FaceUp = faceUp;
    public readonly bool Known = known;
}

[Serializable, NetSerializable]
public sealed class PlayingCardHandComponentState(List<int> cards, bool faceUp, bool known) : ComponentState
{
    public readonly List<int> Cards = cards;
    public readonly bool FaceUp = faceUp;
    public readonly bool Known = known;
}

[Serializable, NetSerializable]
public sealed class PlayingCardDeckComponentState(int count, int maxCards) : ComponentState
{
    public readonly int Count = count;
    public readonly int MaxCards = maxCards;
}
