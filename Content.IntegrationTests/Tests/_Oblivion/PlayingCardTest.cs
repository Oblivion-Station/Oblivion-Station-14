// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Tests.Interaction;
using Content.Shared._RMC14.PlayingCards;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._Oblivion;

/// <summary>
/// Jogo de cartas portado do RMC-14 (PR #10). O invariante central: nenhuma
/// jogada cria, duplica ou perde carta. Somando baralhos, mãos e cartas soltas,
/// o conjunto continua sendo o baralho original.
/// </summary>
public sealed class PlayingCardTest : InteractionTest
{
    private const string Deck = "RMCPlayingCardDeck";

    protected override string PlayerPrototype => "MobHuman";

    /// <summary>Todas as cartas existentes no servidor, codificadas.</summary>
    private List<int> AllCards()
    {
        var cards = new List<int>();
        var decks = SEntMan.EntityQueryEnumerator<PlayingCardDeckComponent>();
        while (decks.MoveNext(out var uid, out var deck))
        {
            if (!SEntMan.IsQueuedForDeletion(uid))
                cards.AddRange(deck.CardOrder);
        }

        var hands = SEntMan.EntityQueryEnumerator<PlayingCardHandComponent>();
        while (hands.MoveNext(out var uid, out var hand))
        {
            if (!SEntMan.IsQueuedForDeletion(uid))
                cards.AddRange(hand.Cards);
        }

        var single = SEntMan.EntityQueryEnumerator<PlayingCardComponent>();
        while (single.MoveNext(out var uid, out var card))
        {
            if (!SEntMan.IsQueuedForDeletion(uid))
                cards.Add(SharedPlayingCardSystem.EncodeCard(card.Suit, card.Rank));
        }

        cards.Sort();
        return cards;
    }

    private List<T> All<T>() where T : IComponent
    {
        var list = new List<T>();
        var query = SEntMan.EntityQueryEnumerator<T>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (!SEntMan.IsQueuedForDeletion(uid))
                list.Add(comp);
        }

        return list;
    }

    private static List<int> FullDeck()
    {
        var cards = new List<int>();
        foreach (var suit in Enum.GetValues<CardSuit>())
        {
            foreach (var rank in Enum.GetValues<CardRank>())
            {
                cards.Add(SharedPlayingCardSystem.EncodeCard(suit, rank));
            }
        }

        cards.Sort();
        return cards;
    }

    private async Task AssertConserved(List<int> expected, string step)
    {
        await RunTicks(2);
        await Server.WaitAssertion(() =>
            Assert.That(AllCards(), Is.EqualTo(expected), $"Cartas criadas, duplicadas ou perdidas: {step}"));
    }

    private async Task RunVerb(NetEntity target, string locId)
    {
        await Server.WaitPost(() =>
        {
            // Loc precisa do contexto de IoC da thread do servidor.
            var text = Loc.GetString(locId);
            var verbs = SEntMan.System<SharedVerbSystem>()
                .GetLocalVerbs(ToServer(target), SPlayer, typeof(AlternativeVerb));
            var verb = verbs.FirstOrDefault(v => v.Text == text);
            Assert.That(verb, Is.Not.Null, $"Verbo '{text}' não encontrado.");
            verb!.Act!.Invoke();
        });
        await RunTicks(2);
    }

    private async Task DropAllButCardHands()
    {
        await Server.WaitPost(() =>
        {
            foreach (var held in HandSys.EnumerateHeld((SPlayer, Hands)).ToList())
            {
                if (!SEntMan.HasComponent<PlayingCardHandComponent>(held))
                    HandSys.TryDrop((SPlayer, Hands), held);
            }
        });
        await RunTicks(1);
    }

    private async Task DropEverything()
    {
        await Server.WaitPost(() =>
        {
            foreach (var held in HandSys.EnumerateHeld((SPlayer, Hands)).ToList())
                HandSys.TryDrop((SPlayer, Hands), held);
        });
        await RunTicks(1);
    }

    private async Task<NetEntity> OnlyCardHand()
    {
        var hand = NetEntity.Invalid;
        await Server.WaitPost(() =>
        {
            var query = SEntMan.EntityQueryEnumerator<PlayingCardHandComponent>();
            Assert.That(query.MoveNext(out var uid, out _), Is.True, "Nenhuma mão de cartas.");
            hand = SEntMan.GetNetEntity(uid);
            Assert.That(query.MoveNext(out _, out _), Is.False, "Mais de uma mão de cartas.");
        });
        return hand;
    }

    private PlayingCardDeckComponent DeckComp(NetEntity deck) =>
        SEntMan.GetComponent<PlayingCardDeckComponent>(ToServer(deck));

    [Test]
    public async Task DeckStartsWithAllFiftyTwoUniqueCards()
    {
        var deck = await SpawnTarget(Deck);
        await RunTicks(1);

        await Server.WaitAssertion(() =>
        {
            var order = DeckComp(deck).CardOrder.OrderBy(c => c).ToList();
            Assert.That(order, Is.EqualTo(FullDeck()));
        });
    }

    [Test]
    public async Task ClientNeverReceivesHiddenCards()
    {
        var deck = await SpawnTarget(Deck);
        await RunTicks(5);

        // Baralho: o cliente sabe quantas cartas há, nunca quais nem em que ordem.
        await Client.WaitAssertion(() =>
        {
            var clientDeck = CEntMan.GetComponent<PlayingCardDeckComponent>(ToClient(deck));
            Assert.That(clientDeck.CardOrder, Has.Count.EqualTo(52));
            Assert.That(clientDeck.CardOrder.Distinct().Count(), Is.EqualTo(1), "A ordem do baralho vazou para o cliente.");
        });

        // Carta comprada sai virada para baixo: o cliente não recebe naipe nem valor.
        await RunVerb(deck, "rmc-playing-card-verb-draw-5");
        var hand = await OnlyCardHand();
        await RunTicks(5);
        await Client.WaitAssertion(() =>
        {
            var clientHand = CEntMan.GetComponent<PlayingCardHandComponent>(ToClient(hand));
            Assert.That(clientHand.Known, Is.False);
            Assert.That(clientHand.Cards, Has.Count.EqualTo(5));
            Assert.That(clientHand.Cards.Distinct().Count(), Is.EqualTo(1), "Mão virada para baixo vazou para o cliente.");
        });

        // Virada para cima na mão do próprio jogador: agora ele vê.
        await RunVerb(hand, "rmc-playing-card-verb-flip");
        await RunTicks(5);
        List<int> serverCards = default!;
        await Server.WaitPost(() => serverCards = SEntMan.GetComponent<PlayingCardHandComponent>(ToServer(hand)).Cards.ToList());
        await Client.WaitAssertion(() =>
        {
            var clientHand = CEntMan.GetComponent<PlayingCardHandComponent>(ToClient(hand));
            Assert.That(clientHand.Known, Is.True);
            Assert.That(clientHand.Cards, Is.EqualTo(serverCards));
        });
    }

    [Test]
    public async Task DrawingFromDeckMovesExactlyOneCard()
    {
        var deck = await PlaceInHands(Deck);
        var start = FullDeck();

        await UseInHand();
        await RunTicks(2);

        await Server.WaitAssertion(() => Assert.That(DeckComp(deck).CardOrder, Has.Count.EqualTo(51)));
        await AssertConserved(start, "comprar uma carta do baralho");

        // A carta comprada sai virada para baixo e com o valor que saiu do baralho.
        await Server.WaitAssertion(() =>
        {
            var cards = All<PlayingCardComponent>();
            Assert.That(cards, Has.Count.EqualTo(1));
            Assert.That(cards[0].FaceUp, Is.False);
        });
    }

    [Test]
    public async Task DrawingUntilEmptyNeverGoesNegative()
    {
        var deck = await SpawnTarget(Deck);
        var start = FullDeck();

        for (var i = 0; i < 60; i++)
        {
            await Activate(deck);
            await DropEverything(); // mãos livres para a próxima compra
        }

        await RunTicks(2);
        await Server.WaitAssertion(() => Assert.That(DeckComp(deck).CardOrder, Is.Empty));
        await AssertConserved(start, "comprar 60 vezes de um baralho de 52");
    }

    [Test]
    public async Task DrawVerbsSplitTheDeckWithoutLosingCards()
    {
        var deck = await SpawnTarget(Deck);
        var start = FullDeck();

        await RunVerb(deck, "rmc-playing-card-verb-draw-5");
        await Server.WaitAssertion(() => Assert.That(DeckComp(deck).CardOrder, Has.Count.EqualTo(47)));
        await AssertConserved(start, "comprar 5");

        await DropEverything();

        await RunVerb(deck, "rmc-playing-card-verb-draw-half");
        await Server.WaitAssertion(() => Assert.That(DeckComp(deck).CardOrder, Has.Count.EqualTo(24)));
        await AssertConserved(start, "comprar metade");

        await DropEverything();

        await RunVerb(deck, "rmc-playing-card-verb-draw-all");
        await Server.WaitAssertion(() => Assert.That(DeckComp(deck).CardOrder, Is.Empty));
        await AssertConserved(start, "comprar tudo");

        // Com o baralho vazio, os verbos de compra não podem criar nada.
        await RunVerb(deck, "rmc-playing-card-verb-draw-5");
        await AssertConserved(start, "comprar 5 de um baralho vazio");
    }

    [Test]
    public async Task CombiningCardsAndReturningThemToTheDeck()
    {
        var deck = await SpawnTarget(Deck);
        var start = FullDeck();

        // Duas cartas: uma na mão, outra no chão; usar uma na outra forma uma mão.
        await Activate(deck);
        await DropEverything();
        await Activate(deck);
        await RunTicks(2);

        await Server.WaitAssertion(() =>
            Assert.That(All<PlayingCardComponent>().Count, Is.EqualTo(2)));

        EntityUid loose = default;
        await Server.WaitPost(() =>
        {
            var held = HandSys.GetActiveItem((SPlayer, Hands));
            var query = SEntMan.EntityQueryEnumerator<PlayingCardComponent>();
            while (query.MoveNext(out var uid, out _))
            {
                if (uid != held)
                    loose = uid;
            }
        });

        var looseNet = SEntMan.GetNetEntity(loose);
        await Interact(looseNet, SEntMan.GetNetCoordinates(SEntMan.GetComponent<TransformComponent>(loose).Coordinates));
        await RunTicks(2);

        await Server.WaitAssertion(() =>
        {
            Assert.That(All<PlayingCardHandComponent>().Count, Is.EqualTo(1), "Duas cartas viram uma mão.");
            Assert.That(All<PlayingCardHandComponent>().Single().Cards, Has.Count.EqualTo(2));
        });
        await AssertConserved(start, "juntar duas cartas");

        // Devolver a mão inteira ao baralho.
        await Interact(deck, TargetCoords);
        await RunTicks(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(DeckComp(deck).CardOrder, Has.Count.EqualTo(52));
            Assert.That(All<PlayingCardHandComponent>(), Is.Empty);
        });
        await AssertConserved(start, "devolver a mão ao baralho");
    }

    [Test]
    public async Task DrawingFromHandDownToTheLastCard()
    {
        var deck = await SpawnTarget(Deck);
        var start = FullDeck();

        await RunVerb(deck, "rmc-playing-card-verb-draw-5");
        var hand = await OnlyCardHand();

        // A mão está virada para baixo: usar na mão compra a carta de cima.
        for (var i = 0; i < 4; i++)
        {
            await DropAllButCardHands();
            await Activate(hand);
            await AssertConserved(start, $"comprar da mão ({i + 1})");
        }

        // Com uma carta só, a mão vira uma carta solta e deixa de existir.
        await RunTicks(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(All<PlayingCardHandComponent>(), Is.Empty);
            Assert.That(All<PlayingCardComponent>().Count, Is.EqualTo(5));
        });
        await AssertConserved(start, "última carta da mão");
    }

    [Test]
    public async Task HandMenuIgnoresStaleOrInvalidPicks()
    {
        var deck = await SpawnTarget(Deck);
        var start = FullDeck();

        await RunVerb(deck, "rmc-playing-card-verb-draw-5");
        var hand = await OnlyCardHand();
        await RunVerb(hand, "rmc-playing-card-verb-flip");

        List<int> cards = default!;
        await Server.WaitPost(() => cards = SEntMan.GetComponent<PlayingCardHandComponent>(ToServer(hand)).Cards.ToList());

        await Activate(hand); // abre o menu da mão virada para cima
        await RunTicks(2);

        // Índice fora do intervalo e carta esperada diferente: nada acontece.
        await SendBui(PlayingCardHandUi.Key, new PlayingCardHandBuiMsg(99, cards[0]), hand);
        await SendBui(PlayingCardHandUi.Key, new PlayingCardHandBuiMsg(-1, cards[0]), hand);
        await SendBui(PlayingCardHandUi.Key, new PlayingCardHandBuiMsg(0, cards[1]), hand);
        await RunTicks(2);
        await Server.WaitAssertion(() =>
            Assert.That(SEntMan.GetComponent<PlayingCardHandComponent>(ToServer(hand)).Cards, Is.EqualTo(cards)));

        // Escolha válida tira exatamente aquela carta.
        await SendBui(PlayingCardHandUi.Key, new PlayingCardHandBuiMsg(2, cards[2]), hand);
        await RunTicks(2);
        await Server.WaitAssertion(() =>
        {
            var left = SEntMan.GetComponent<PlayingCardHandComponent>(ToServer(hand)).Cards;
            Assert.That(left, Has.Count.EqualTo(4));
            Assert.That(left, Does.Not.Contain(cards[2]));
        });
        await AssertConserved(start, "escolher carta pelo menu");
    }

    [Test]
    public async Task FullDeckRefusesExtraCards()
    {
        var deck = await SpawnTarget(Deck);
        var extra = await SpawnTarget(Deck); // segundo baralho como fonte de cartas
        await RunTicks(1);

        await Activate(extra);
        await RunTicks(2);

        // Baralho cheio (52): a carta extra fica com o jogador.
        await Interact(deck, TargetCoords);
        await RunTicks(2);
        await Server.WaitAssertion(() =>
        {
            Assert.That(DeckComp(deck).CardOrder, Has.Count.EqualTo(52));
            Assert.That(All<PlayingCardComponent>().Count, Is.EqualTo(1));
        });
    }
}
