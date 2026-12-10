// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Transforms;
using osu.Framework.Input.Events;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.Matchmaking;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Screens.OnlinePlay.Matchmaking.Queue
{
    public partial class ScreenQueue
    {
        public partial class PoolSelector : CompositeDrawable
        {
            private static readonly IEasingFunction strip_resize = new CubicBezierEasingFunction(0.7, 0, 0.3, 1);

            public readonly Bindable<IReadOnlyList<MatchmakingPool>?> AvailablePools = new Bindable<IReadOnlyList<MatchmakingPool>?>([]);
            public readonly Bindable<MatchmakingPool?> SelectedPool = new Bindable<MatchmakingPool?>();

            public readonly IBindable<bool> Enabled = new Bindable<bool>();

            private readonly Circle strip;
            private readonly SimpleHorizontalFlowContainer<SelectorButton> poolFlow;

            private readonly OsuSpriteText dot;
            private readonly OsuSpriteText pageTitle;

            private readonly OsuSpriteText selectedPoolLabel;

            [Resolved]
            private OsuColour colours { get; set; } = null!;

            public PoolSelector()
            {
                RelativeSizeAxes = Axes.X;
                Height = 100;

                InternalChild = new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Horizontal = 60 },
                    ColumnDimensions = new[]
                    {
                        new Dimension(),
                        new Dimension(GridSizeMode.AutoSize),
                        new Dimension(),
                    },
                    Content = new[]
                    {
                        new Drawable?[]
                        {
                            // TODO: This should update to reflect the currently shown page of the
                            //       lobby/queue screen, once these are implemented.
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Spacing = new Vector2(6),
                                Direction = FillDirection.Horizontal,
                                Children = new Drawable[]
                                {
                                    new OsuSpriteText
                                    {
                                        Anchor = Anchor.CentreLeft,
                                        Origin = Anchor.CentreLeft,
                                        Font = OsuFont.TorusAlternate.With(size: 24),
                                        Text = "Ranked Play",
                                    },
                                    dot = new OsuSpriteText
                                    {
                                        Anchor = Anchor.CentreLeft,
                                        Origin = Anchor.CentreLeft,
                                        Font = OsuFont.TorusAlternate.With(size: 24),
                                        Text = "·",
                                    },
                                    pageTitle = new OsuSpriteText
                                    {
                                        Anchor = Anchor.CentreLeft,
                                        Origin = Anchor.CentreLeft,
                                        Font = OsuFont.TorusAlternate.With(size: 24),
                                        Text = "Lobby",
                                    },
                                },
                            },
                            new Container
                            {
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                                AutoSizeAxes = Axes.X,
                                Height = SelectorButton.SIZE.Y + 6,
                                Children = new Drawable[]
                                {
                                    strip = new Circle
                                    {
                                        Name = "Selected pool indicator",
                                        Anchor = Anchor.TopLeft,
                                        Origin = Anchor.TopCentre,
                                        Height = 4,
                                        Colour = Color4.White,
                                        Alpha = 0,
                                    },
                                    poolFlow = new SimpleHorizontalFlowContainer<SelectorButton>
                                    {
                                        AutoSizeAxes = Axes.X,
                                        Height = SelectorButton.SIZE.Y,
                                        Anchor = Anchor.BottomCentre,
                                        Origin = Anchor.BottomCentre,
                                        Spacing = 8,
                                    },
                                },
                            },
                            selectedPoolLabel = new OsuSpriteText
                            {
                                Name = @"Pool name",
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Font = OsuFont.TorusAlternate.With(size: 24),
                            },
                        },
                    },
                };
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                dot.Colour = pageTitle.Colour = colours.Yellow;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                AvailablePools.BindValueChanged(onPoolsChanged, true);
                SelectedPool.BindValueChanged(_ => onSelectedPoolChanged(), true);
                Enabled.BindValueChanged(_ => strip.FadeColour(Enabled.Value ? Color4.White : colours.Gray9, 200, Easing.OutQuint), true);
            }

            private void onPoolsChanged(ValueChangedEvent<IReadOnlyList<MatchmakingPool>?> e)
            {
                poolFlow.Clear();

                if (e.NewValue == null)
                    return;

                foreach ((int i, var pool) in e.NewValue.Index())
                {
                    poolFlow.Add(new SelectorButton(pool)
                    {
                        Enabled = { BindTarget = Enabled },
                        SelectedPool = { BindTarget = SelectedPool },
                        Anchor = Anchor.CentreLeft,
                        Origin = Anchor.CentreLeft,
                        Alpha = 0,
                        AlwaysPresent = true,
                    }.With(b => b.OnLoadComplete += _ => b.Appear(i * 40)));
                }

                onSelectedPoolChanged();
            }

            private void onSelectedPoolChanged()
            {
                if (SelectedPool.Value == null || AvailablePools.Value == null)
                {
                    strip.ResizeWidthTo(0, 400, Easing.OutQuint).FadeOut(100);
                    return;
                }

                selectedPoolLabel.Text = SelectedPool.Value?.Name ?? string.Empty;

                int selectedIndex = AvailablePools.Value.Index().First(el => el.Item.Equals(SelectedPool.Value)).Index;
                float dest = selectedIndex * (SelectorButton.SIZE.X + poolFlow.Spacing) + SelectorButton.SIZE.X / 2;

                strip.MoveToX(dest, 400, Easing.OutElasticQuarter);

                if (!strip.IsPresent)
                {
                    strip.MoveToX(dest)
                         .Delay(150)
                         .FadeIn(50)
                         .ResizeWidthTo(32, 400, Easing.OutQuint);
                }
            }

            protected override bool OnKeyDown(KeyDownEvent e)
            {
                var currentSelection = poolFlow.SingleOrDefault(b => b.IsSelected);

                switch (e.Key)
                {
                    case Key.Left:
                    {
                        var next = poolFlow.Reverse().SkipWhile(b => b != currentSelection).Skip(1).FirstOrDefault();
                        (next ?? poolFlow.Last()).TriggerClickWithSound();
                        return true;
                    }

                    case Key.Right:
                    {
                        var next = poolFlow.SkipWhile(b => b != currentSelection).Skip(1).FirstOrDefault();
                        (next ?? poolFlow.First()).TriggerClickWithSound();
                        return true;
                    }
                }

                return false;
            }

            private partial class SelectorButton : OsuAnimatedButton
            {
                public static readonly Vector2 SIZE = new Vector2(100, 70);

                private const float icon_size = 34;

                private static readonly IEasingFunction appear_move = new CubicBezierEasingFunction(0, 0, 0, 1);

                public bool IsSelected => SelectedPool.Value?.Equals(pool) == true;

                public readonly Bindable<MatchmakingPool?> SelectedPool = new Bindable<MatchmakingPool?>();

                [Resolved]
                private RulesetStore rulesetStore { get; set; } = null!;

                [Resolved]
                private OverlayColourProvider colourProvider { get; set; } = null!;

                private readonly MatchmakingPool pool;

                private Box background = null!;

                public SelectorButton(MatchmakingPool pool)
                {
                    Size = SIZE;

                    this.pool = pool;
                    ScaleOnMouseDown = 0.9f;
                }

                [BackgroundDependencyLoader]
                private void load()
                {
                    Content.Masking = true;
                    Content.CornerRadius = 10;
                    Content.CornerExponent = 10;
                    Content.EdgeEffect = default;

                    Ruleset? rulesetInstance = rulesetStore.GetRuleset(pool.RulesetId)?.CreateInstance();

                    string rulesetName = rulesetInstance?.Description ?? string.Empty;
                    if (pool.Variant != 0)
                        rulesetName += $" {pool.Variant}K";

                    Add(background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        Depth = float.MaxValue,
                        Colour = colourProvider.Highlight2,
                        Alpha = 0,
                    });

                    Add(new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Direction = FillDirection.Vertical,
                        Spacing = new Vector2(4),
                        Children = new Drawable[]
                        {
                            new Container
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                Size = new Vector2(icon_size),
                                Child = createIcon(),
                            },
                            new OsuSpriteText
                            {
                                Anchor = Anchor.TopCentre,
                                Origin = Anchor.TopCentre,
                                Font = OsuFont.Torus.With(size: 18, weight: FontWeight.SemiBold),
                                Text = rulesetName,
                            }
                        },
                    });

                    Action = () => SelectedPool.Value = pool;
                }

                protected override void LoadComplete()
                {
                    base.LoadComplete();

                    SelectedPool.BindValueChanged(onSelectionChanged, true);
                }

                private void onSelectionChanged(ValueChangedEvent<MatchmakingPool?> _)
                {
                    if (IsSelected)
                        background.FadeIn(200, Easing.OutQuint);
                    else
                        background.FadeOut(200, Easing.OutQuint);
                }

                public void Appear(int delay)
                {
                    this.Delay(delay)
                        .MoveToY(-50)
                        .FadeOut()
                        .MoveToY(0, 400, appear_move)
                        .FadeIn(400, Easing.Out);
                }

                private Drawable createIcon()
                {
                    Ruleset? rulesetInstance = rulesetStore.GetRuleset(pool.RulesetId)?.CreateInstance();
                    if (rulesetInstance == null)
                        return Empty();

                    Drawable icon = rulesetInstance.CreateIcon().With(d => d.RelativeSizeAxes = Axes.Both);

                    if (pool.Variant == 0)
                        return icon;

                    return new BufferedContainer
                    {
                        RelativeSizeAxes = Axes.Both,
                        BackgroundColour = new Color4(255, 255, 255, 0),
                        Children = new[]
                        {
                            icon,
                            new Container
                            {
                                Anchor = Anchor.BottomRight,
                                Origin = Anchor.BottomRight,
                                Size = icon_size * new Vector2(0.4f, 0.28f),
                                Children = new Drawable[]
                                {
                                    new Box
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                    },
                                    new OsuSpriteText
                                    {
                                        Anchor = Anchor.Centre,
                                        Origin = Anchor.Centre,
                                        Text = $"{pool.Variant}K",
                                        Shadow = false,
                                        Font = OsuFont.Default.With(size: icon_size * 0.3f, weight: FontWeight.Bold),
                                        UseFullGlyphHeight = false,
                                        Blending = new BlendingParameters
                                        {
                                            AlphaEquation = BlendingEquation.ReverseSubtract
                                        }
                                    }
                                }
                            }
                        }
                    };
                }
            }
        }
    }
}
