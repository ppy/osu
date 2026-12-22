// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Diagnostics;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Drawables;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2.Argon
{
    public partial class ArgonBeatmapInfoPanel : CompositeDrawable, ISerialisableDrawable, IAnimatableSkinnable
    {
        public const float WIDTH = 560;
        public const float HEIGHT = 150;
        public const float SUB_WEDGE_HEIGHT = 40;

        private const float text_padding = 8 + ShearedButton.CORNER_RADIUS;
        private const float icon_size = 24;

        private DrawableSample? popInSample;

        public static EdgeEffectParameters CreateShadowEdgeEffect() => new EdgeEffectParameters
        {
            Type = EdgeEffectType.Shadow,
            Radius = 4,
            Hollow = true,
            Colour = Colour4.Black.Opacity(0.2f),
        };

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private IBindable<StarDifficulty> starDifficulty { get; set; } = null!;

        private Container content = null!;
        private BeatmapSetOnlineStatusPill statusPill = null!;
        private MarqueeContainer titleText = null!;
        private MarqueeContainer artistText = null!;
        private Container rulesetIconContainer = null!;
        private StarRatingDisplay starRatingDisplay = null!;
        private MarqueeContainer difficultyText = null!;

        public ArgonBeatmapInfoPanel()
        {
            // default size specifications must reside in constructor specifically so that users can customise them
            // putting them in BDL will lead to user values getting overridden by defaults
            Width = WIDTH;
            Height = HEIGHT;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, AudioManager audio)
        {
            InternalChildren =
            [
                content = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Shear = OsuGame.SHEAR,
                    Masking = true,
                    CornerRadius = ShearedButton.CORNER_RADIUS,
                    EdgeEffect = CreateShadowEdgeEffect(),
                    Children =
                    [
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Children =
                            [
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = colourProvider.Background3.Opacity(0.9f),
                                },
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Anchor = Anchor.BottomLeft,
                                    Origin = Anchor.BottomLeft,
                                    Direction = FillDirection.Vertical,
                                    Padding = new MarginPadding
                                    {
                                        Left = text_padding + HEIGHT * OsuGame.SHEAR.X,
                                        Right = 30,
                                        Bottom = SUB_WEDGE_HEIGHT + 8,
                                    },
                                    Shear = -OsuGame.SHEAR,
                                    Children = new Drawable[]
                                    {
                                        statusPill = new BeatmapSetOnlineStatusPill
                                        {
                                            Animated = false,
                                        },
                                        titleText = new MarqueeContainer
                                        {
                                            RelativeSizeAxes = Axes.X,
                                        },
                                        artistText = new MarqueeContainer
                                        {
                                            RelativeSizeAxes = Axes.X,
                                        },
                                    }
                                },
                            ]
                        },
                        new Container
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = SUB_WEDGE_HEIGHT,
                            Anchor = Anchor.BottomLeft,
                            Origin = Anchor.BottomLeft,
                            Masking = true,
                            CornerRadius = ShearedButton.CORNER_RADIUS,
                            Children =
                            [
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = colourProvider.Background5,
                                },
                                new GridContainer
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Shear = -OsuGame.SHEAR,
                                    Padding = new MarginPadding
                                    {
                                        Left = text_padding + (HEIGHT - SUB_WEDGE_HEIGHT) * OsuGame.SHEAR.X,
                                        Right = text_padding,
                                    },
                                    ColumnDimensions =
                                    [
                                        new Dimension(GridSizeMode.AutoSize),
                                        new Dimension(GridSizeMode.AutoSize),
                                        new Dimension(),
                                    ],
                                    Content = new[]
                                    {
                                        new Drawable[]
                                        {
                                            rulesetIconContainer = new Container
                                            {
                                                Size = new Vector2(icon_size),
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                                Margin = new MarginPadding { Right = 5, },
                                            },
                                            starRatingDisplay = new StarRatingDisplay(new StarDifficulty())
                                            {
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                                Scale = new Vector2(1.2f),
                                                Margin = new MarginPadding { Right = 5, },

                                                Current = { BindTarget = starDifficulty },
                                            },
                                            new Container
                                            {
                                                RelativeSizeAxes = Axes.X,
                                                AutoSizeAxes = Axes.Y,
                                                Masking = true,
                                                Anchor = Anchor.CentreLeft,
                                                Origin = Anchor.CentreLeft,
                                                Child = difficultyText = new MarqueeContainer
                                                {
                                                    RelativeSizeAxes = Axes.X,
                                                    Anchor = Anchor.CentreLeft,
                                                    Origin = Anchor.CentreLeft,
                                                },
                                            }
                                        },
                                    },
                                }
                            ],
                        },
                    ],
                },
                popInSample = new DrawableSample(audio.Samples.Get(@"Results/V2/rank-swoosh-in"))
                {
                    Balance = { Value = -OsuGameBase.SFX_STEREO_STRENGTH },
                    Frequency = { Value = 1.25f },
                    Volume = { Value = 0.5f },
                },
            ];
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateScore(), true);
            starDifficulty.BindValueChanged(_ => updateStarDifficulty(), true);
        }

        private void updateScore()
        {
            Debug.Assert(score.Value.Beatmap != null);

            statusPill.Status = score.Value.Beatmap.Status;
            titleText.CreateContent = () => new OsuSpriteText
            {
                Text = new RomanisableString(score.Value.Beatmap.Metadata.TitleUnicode, score.Value.Beatmap.Metadata.Title),
                Font = OsuFont.Style.Title.With(size: 36),
            };
            artistText.CreateContent = () => new OsuSpriteText
            {
                Text = new RomanisableString(score.Value.Beatmap.Metadata.ArtistUnicode, score.Value.Beatmap.Metadata.Artist),
                Font = OsuFont.Style.Heading2.With(size: 24),
            };

            rulesetIconContainer.Clear();
            var ruleset = score.Value.Ruleset.CreateInstance();
            rulesetIconContainer.Add(ruleset.CreateIcon().With(i => i.Size = new Vector2(icon_size)));

            difficultyText.CreateContent = () =>
            {
                var flow = new OsuTextFlowContainer(t => t.Font = OsuFont.Style.Heading2)
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Margin = new MarginPadding { Bottom = 2, },
                };
                flow.AddText(score.Value.Beatmap.DifficultyName, t => t.Font = OsuFont.Style.Heading2.With(size: 22));
                // TODO: unlocalised until text flow can do formatting on localisable string placeholders
                flow.AddText(" mapped by ", t => t.Font = OsuFont.Style.Caption1.With(size: 18));
                flow.AddText(score.Value.Beatmap.Metadata.Author.Username, t => t.Font = OsuFont.Style.Caption1.With(size: 18, weight: FontWeight.SemiBold));

                return flow;
            };
        }

        private void updateStarDifficulty()
        {
            starRatingDisplay.Current.Value = starDifficulty.Value;
        }

        protected override void Update()
        {
            base.Update();

            var col = starRatingDisplay.ForegroundTextColour;
            rulesetIconContainer.Colour = col;
            difficultyText.Colour = col;
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion

        #region IAnimatableSkinnable

        [SettingSource(typeof(SkinnableComponentStrings), nameof(SkinnableComponentStrings.ScreenAnimationGroup), nameof(SkinnableComponentStrings.ScreenAnimationGroupDescription))]
        public BindableInt GroupNumber { get; } = new BindableInt
        {
            MinValue = 0,
            MaxValue = 10,
        };

        int IAnimatableSkinnable.GroupNumber => GroupNumber.Value;

        public double StartAnimating(double startTime)
        {
            const double transition_duration = 500;

            FinishAnimating();

            content.FadeOut()
                   .MoveToOffset(new Vector2(-50, 0));

            using (BeginAbsoluteSequence(startTime))
            {
                content.FadeIn(transition_duration, Easing.OutQuint)
                       .MoveToOffset(new Vector2(50, 0), transition_duration, Easing.OutQuint);

                Schedule(() => popInSample?.Play());
                return content.LatestTransformEndTime;
            }
        }

        public void FinishAnimating()
        {
            content.FinishTransforms();
        }

        #endregion
    }
}
