// SPDX-License-Identifier: MIT
// Portado de https://github.com/RMC-14/RMC-14 (PR #9173)
using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._RMC14.PlayingCards;
using JetBrains.Annotations;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._RMC14.PlayingCards;

/// <summary>
/// BoundUserInterface para exibir e interagir com uma mão de cartas.
/// Portado do RMC-14 (PR #9173).
/// </summary>
[UsedImplicitly]
public sealed partial class PlayingCardHandBui : BoundUserInterface
{
    [Dependency] private IClyde _displayManager = default!;
    [Dependency] private IEyeManager _eye = default!;

    private readonly TransformSystem _transform;
    private readonly SpriteSystem _sprite;
    private readonly SharedPlayingCardSystem _cards;

    private static readonly ResPath CardRsiPath = new("_RMC14/Objects/Fun/playing_cards.rsi");

    /// <summary>
    /// Cards per radial page. One ring with every card grows the radius until
    /// buttons fall off-screen, so large hands are paginated across layers.
    /// </summary>
    private const int PageSize = 12;

    private PlayingCardHandMenu? _menu;
    private readonly List<RadialContainer> _pageContainers = new();

    public PlayingCardHandBui(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        IoCManager.InjectDependencies(this);

        _transform = EntMan.System<TransformSystem>();
        _sprite = EntMan.System<SpriteSystem>();
        _cards = EntMan.System<SharedPlayingCardSystem>();
    }

    protected override void Open()
    {
        base.Open();
        _menu = this.CreateWindow<PlayingCardHandMenu>();

        if (EntMan.Deleted(Owner))
            return;

        Refresh();

        var vpSize = _displayManager.ScreenSize;
        var pos = _eye.WorldToScreen(_transform.GetMapCoordinates(Owner).Position) / vpSize;
        _menu.OpenCenteredAt(pos);
    }

    public void Refresh()
    {
        if (_menu == null)
            return;

        if (!EntMan.TryGetComponent(Owner, out PlayingCardHandComponent? hand))
            return;

        // Another player flipped the hand face down: close instead of showing
        // faces, and never offer specific-card selection.
        if (!hand.FaceUp || !hand.Known)
        {
            Close();
            return;
        }

        // Rebuild pages from scratch. Show the first layer first so adding
        // containers below cannot trip the radial menu layer tracking when
        // the previously active page is removed.
        _menu.Cards.Visible = true;
        _menu.Cards.Children.Clear();
        foreach (var container in _pageContainers)
            _menu.RemoveChild(container);
        _pageContainers.Clear();

        var pageCount = Math.Max(1, (hand.Cards.Count + PageSize - 1) / PageSize);
        var containers = new List<RadialContainer> { _menu.Cards };

        for (var page = 1; page < pageCount; page++)
        {
            var container = new RadialContainer
            {
                Name = $"CardsPage{page}",
                HorizontalExpand = true,
                VerticalExpand = true,
                Visible = false,
            };
            _menu.AddChild(container);
            _pageContainers.Add(container);
            containers.Add(container);
        }

        for (var page = 0; page < pageCount; page++)
        {
            var container = containers[page];
            var start = page * PageSize;
            var end = Math.Min(start + PageSize, hand.Cards.Count);

            for (var i = start; i < end; i++)
            {
                var encoded = hand.Cards[i];
                var (suit, rank) = SharedPlayingCardSystem.DecodeCard(encoded);
                var stateName = SharedPlayingCardSystem.GetCardStateName(suit, rank);

                var suitName = _cards.GetSuitDisplayName(suit);
                var rankName = _cards.GetRankDisplayName(rank);

                var button = new RadialMenuButton
                {
                    StyleClasses = { "RadialMenuButton" },
                    SetSize = new Vector2(64, 64),
                    ToolTip = Loc.GetString("rmc-playing-card-tooltip",
                        ("rank", FormattedMessage.RemoveMarkupPermissive(rankName)),
                        ("suit", FormattedMessage.RemoveMarkupPermissive(suitName))),
                };

                var specifier = new SpriteSpecifier.Rsi(CardRsiPath, stateName);
                var texture = new TextureRect
                {
                    TextureScale = new Vector2(2f, 2f),
                    Texture = _sprite.Frame0(specifier),
                    Stretch = TextureRect.StretchMode.KeepAspectCentered,
                };

                var cardIndex = i;
                button.OnButtonDown += _ =>
                {
                    SendPredictedMessage(new PlayingCardHandBuiMsg(cardIndex, encoded));
                    Close();
                };

                button.AddChild(texture);
                container.AddChild(button);
            }

            if (page > 0)
            {
                container.AddChild(MakePagerButton(containers[page - 1], "◀",
                    Loc.GetString("rmc-playing-card-page-prev")));
            }

            if (page < pageCount - 1)
            {
                container.AddChild(MakePagerButton(containers[page + 1], "▶",
                    Loc.GetString("rmc-playing-card-page-next")));
            }
        }
    }

    private RadialMenuButton MakePagerButton(RadialContainer target, string text, string toolTip)
    {
        var button = new RadialMenuButton
        {
            StyleClasses = { "RadialMenuButton" },
            SetSize = new Vector2(64, 64),
            ToolTip = toolTip,
            TargetLayer = target,
        };

        var label = new Label
        {
            Text = text,
            HorizontalAlignment = Control.HAlignment.Center,
            VerticalAlignment = Control.VAlignment.Center,
        };
        button.AddChild(label);
        return button;
    }
}
