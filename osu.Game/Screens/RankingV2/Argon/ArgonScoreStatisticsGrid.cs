// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Overlays;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.Play.HUD;
using osu.Game.Skinning;
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.RankingV2.Argon
{
    public partial class ArgonScoreStatisticsGrid : CompositeDrawable, ISerialisableDrawable, IAnimatableSkinnable
    {
        private const double cell_fade_in_time = 600;
        private const double cell_fade_in_overlap = cell_fade_in_time - 80;

        private StatisticsCell accuracyCell = null!;
        private StatisticsCell comboCell = null!;
        private StatisticsCell ppCell = null!;
        private GridContainer basicStatsFirstRow = null!;
        private GridContainer basicStatsSecondRow = null!;
        private GridContainer extendedStatsRow = null!;
        private ModCell modCell = null!;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private IBindable<PerformanceBreakdown?>? performance { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        public ArgonScoreStatisticsGrid()
        {
            AutoSizeAxes = Axes.Y;

            // default size specifications must reside in constructor specifically so that users can customise them
            // putting them in BDL will lead to user values getting overridden by defaults
            Width = 610;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChild = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Anchor = Anchor.BottomLeft,
                Origin = Anchor.BottomLeft,
                Shear = OsuGame.SHEAR,
                Direction = FillDirection.Vertical,
                Children =
                [
                    new GridContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        RowDimensions = [new Dimension(GridSizeMode.AutoSize)],
                        Content = new[]
                        {
                            new Drawable[]
                            {
                                accuracyCell = new StatisticsCell
                                {
                                    Caption = BeatmapsetsStrings.ShowScoreboardHeadersAccuracy,
                                },
                                comboCell = new StatisticsCell
                                {
                                    Caption = BeatmapsetsStrings.ShowScoreboardHeadersCombo,
                                },
                                ppCell = new StatisticsCell
                                {
                                    Caption = ResultsScreenStrings.PerformancePointsHeader,
                                }
                            },
                        },
                    },
                    basicStatsFirstRow = new GridContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        RowDimensions = [new Dimension(GridSizeMode.AutoSize)],
                    },
                    basicStatsSecondRow = new GridContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        RowDimensions = [new Dimension(GridSizeMode.AutoSize)],
                    },
                    extendedStatsRow = new GridContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Margin = new MarginPadding { Top = 10 },
                        RowDimensions = [new Dimension(GridSizeMode.AutoSize)],
                    },
                    modCell = new ModCell
                    {
                        Margin = new MarginPadding { Top = 10 },
                    }
                ]
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateScore(), true);
            performance?.BindValueChanged(_ => setPerformanceValue(score.Value, performance.Value), true);
        }

        protected override void Update()
        {
            base.Update();

            Padding = new MarginPadding { Right = DrawHeight * OsuGame.SHEAR.X };
        }

        private void updateScore()
        {
            var newScore = score.Value;

            var ruleset = newScore.Ruleset.CreateInstance();
            var mods = newScore.Mods.Select(m => m.ToMod(ruleset)).ToArray();

            accuracyCell.Value = newScore.Accuracy.FormatAccuracy();
            accuracyCell.AccentColour = newScore.Accuracy == 1 ? ArgonTotalScorePanel.PERFECT_GRADIENT : null;

            comboCell.Value = newScore.MaxCombo.ToLocalisableString(@"N0");
            comboCell.MaxValue = LocalisableString.Interpolate($@"{newScore.GetMaximumAchievableCombo():N0}x");
            comboCell.AccentColour = newScore.IsPerfect() ? ArgonTotalScorePanel.PERFECT_GRADIENT : null;

            setPerformanceValue(newScore, performance?.Value);

            var hitStatistics = newScore.GetStatisticsForDisplay().ToArray();
            var basicHitStatistics = hitStatistics.Where(s => s.Result.IsBasic()).ToArray();
            var otherHitStatistics = hitStatistics.Where(s => !s.Result.IsBasic()).ToArray();

            basicStatsFirstRow.Content = new[]
            {
                basicHitStatistics.Take(basicHitStatistics.Length > 4 ? basicHitStatistics.Length / 2 : 4).Select(s => new StatisticsCell
                {
                    Caption = s.DisplayName,
                    Value = s.Count.ToLocalisableString(@"N0"),
                    ValueFontSize = 32,
                    MaxValueFontSize = 20,
                    AccentColour = s.Result == HitResult.Miss ? colours.Red1 : colours.ForHitResult(s.Result),
                }).ToArray<Drawable>(),
            };
            basicStatsSecondRow.Content = new[]
            {
                basicHitStatistics.Skip(basicHitStatistics.Length > 4 ? basicHitStatistics.Length / 2 : 4).Where(s => s.Result <= HitResult.Perfect).Select(s => new StatisticsCell
                {
                    Caption = s.DisplayName,
                    Value = s.Count.ToLocalisableString(@"N0"),
                    ValueFontSize = 32,
                    MaxValueFontSize = 20,
                    AccentColour = colours.ForHitResult(s.Result),
                }).ToArray<Drawable>(),
            };
            extendedStatsRow.Content = new[]
            {
                otherHitStatistics.Select(s => new StatisticsCell
                {
                    Caption = s.DisplayName,
                    Value = s.Count.ToLocalisableString(@"N0"),
                    MaxValue = s.MaxCount?.ToLocalisableString(@"N0"),
                    ValueFontSize = 28,
                    MaxValueFontSize = 16,
                }).ToArray<Drawable>(),
            };

            modCell.Alpha = mods.Length > 0 ? 1 : 0;
            modCell.ModDisplay.Current.Value = mods;
        }

        private void setPerformanceValue(IScoreInfo score, PerformanceBreakdown? performanceBreakdown)
        {
            var ruleset = score.Ruleset.CreateInstance();
            var mods = score.Mods.Select(m => m.ToMod(ruleset)).ToArray();
            double? pp = performanceBreakdown?.Performance.Total ?? score.PP;
            bool perfect = false;

            if (pp.HasValue)
            {
                if (performanceBreakdown?.PerfectPerformance.Total is double maxPP)
                {
                    ppCell.Value = ((int)Math.Round(pp.Value, MidpointRounding.AwayFromZero)).ToLocalisableString(@"N0");
                    ppCell.MaxValue = LocalisableString.Interpolate($@"{(int)Math.Round(maxPP, MidpointRounding.AwayFromZero):N0}pp");

                    if (Precision.AlmostEquals(pp.Value, maxPP))
                        perfect = true;
                }
                else
                {
                    ppCell.Value = LocalisableString.Interpolate($@"{(int)Math.Round(pp.Value, MidpointRounding.AwayFromZero):N0}pp");
                    ppCell.MaxValue = null;
                }

                if (score.Beatmap?.Status.GrantsPerformancePoints() != true)
                {
                    ppCell.Alpha = 0.5f;
                    ppCell.TooltipText = ResultsScreenStrings.NoPPForUnrankedBeatmaps;
                }
                else if (hasUnrankedMods(mods, score.IsLegacyScore))
                {
                    ppCell.Alpha = 0.5f;
                    ppCell.TooltipText = ResultsScreenStrings.NoPPForUnrankedMods;
                }
                else if (score.Rank == ScoreRank.F)
                {
                    ppCell.Alpha = 0.5f;
                    ppCell.TooltipText = ResultsScreenStrings.NoPPForFailedScores;
                }
                else
                {
                    ppCell.Alpha = 1f;
                    ppCell.TooltipText = default;
                }
            }
            else
            {
                ppCell.Value = "-";
                ppCell.MaxValue = null;
                ppCell.Alpha = 0.5f;
            }

            ppCell.AccentColour = perfect ? ArgonTotalScorePanel.PERFECT_GRADIENT : null;
        }

        private static bool hasUnrankedMods(IEnumerable<Mod> modsToCheck, bool isLegacyScore)
        {
            if (isLegacyScore)
                modsToCheck = modsToCheck.Where(m => m is not ModClassic);

            return modsToCheck.Any(m => !m.Ranked);
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion

        #region IAnimatableSkinnable

        [SettingSource(typeof(SkinnableComponentStrings), nameof(SkinnableComponentStrings.ScreenAnimationGroup), nameof(SkinnableComponentStrings.ScreenAnimationGroupDescription))]
        public BindableInt GroupNumber { get; } = new BindableInt(2)
        {
            MinValue = 0,
            MaxValue = 10,
        };

        int IAnimatableSkinnable.GroupNumber => GroupNumber.Value;

        public double StartAnimating(double startTime)
        {
            FinishAnimating();

            double lastTransformStartTime = startTime - ArgonScoreRankDisplay.TRANSITION_OVERLAP + 400;

            foreach (var cell in this.ChildrenOfType<StatisticsCell>())
                lastTransformStartTime = cell.StartAnimating(lastTransformStartTime) - cell_fade_in_overlap;

            if (score.Value.Mods.Any())
                lastTransformStartTime = modCell.StartAnimating(lastTransformStartTime);

            return lastTransformStartTime;
        }

        public void FinishAnimating()
        {
            foreach (var cell in this.ChildrenOfType<StatisticsCell>())
                cell.FinishAnimating();

            modCell.FinishAnimating();
        }

        #endregion

        public partial class StatisticsCell : CompositeDrawable, IHasTooltip
        {
            public required LocalisableString Caption { get; init; }

            private LocalisableString value;

            public LocalisableString Value
            {
                get => value;
                set
                {
                    this.value = value;

                    if (IsLoaded)
                        updateState();
                }
            }

            private LocalisableString? maxValue;

            public LocalisableString? MaxValue
            {
                get => value;
                set
                {
                    maxValue = value;

                    if (IsLoaded)
                        updateState();
                }
            }

            public float ValueFontSize { get; init; } = 36;
            public float MaxValueFontSize { get; init; } = 20;

            private ColourInfo? accentColour { get; set; }

            public ColourInfo? AccentColour
            {
                get => accentColour;
                set
                {
                    accentColour = value;

                    if (IsLoaded)
                        updateState();
                }
            }

            private Box backgroundBox = null!;
            private OsuSpriteText captionText = null!;
            private OsuSpriteText valueText = null!;
            private OsuSpriteText maxValueText = null!;
            private Container content = null!;
            private HoverLayer hoverLayer = null!;
            private Container border = null!;

            private const float padding = 5;

            private DrawableSample? cellAppearSample;

            [Resolved]
            private OverlayColourProvider colourProvider { get; set; } = null!;

            [BackgroundDependencyLoader]
            private void load(AudioManager audio)
            {
                RelativeSizeAxes = Axes.X;
                // constant height ensures correctness of transition playback
                // (no jumps from sudden autosize adjustments once components become present)
                Height = ValueFontSize + (ValueFontSize - 12) + 2 * padding;
                Shear = -OsuGame.SHEAR;
                Padding = new MarginPadding { Right = padding, };
                Margin = new MarginPadding { Bottom = padding, };

                InternalChild = content = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Shear = OsuGame.SHEAR,
                    Masking = true,
                    EdgeEffect = ArgonBeatmapInfoPanel.CreateShadowEdgeEffect(),
                    CornerRadius = ShearedButton.CORNER_RADIUS,
                    Children =
                    [
                        // required to workaround border + additive hover layer blend issues.
                        border = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            CornerRadius = ShearedButton.CORNER_RADIUS,
                            Masking = true,
                            Children = new Drawable[]
                            {
                                backgroundBox = new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                },
                            }
                        },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Shear = -OsuGame.SHEAR,
                            Padding = new MarginPadding
                            {
                                Vertical = 5,
                                Horizontal = 7,
                            },
                            Spacing = new Vector2(0, -3),
                            Children =
                            [
                                captionText = new OsuSpriteText
                                {
                                    Text = Caption.ToUpper(),
                                    Blending = BlendingParameters.Additive,
                                    Font = OsuFont.Default.With(size: ValueFontSize - 12, weight: FontWeight.Bold),
                                },
                                new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Direction = FillDirection.Horizontal,
                                    Spacing = new Vector2(3),
                                    Children =
                                    [
                                        valueText = new OsuSpriteText
                                        {
                                            Anchor = Anchor.BottomLeft,
                                            Origin = Anchor.BottomLeft,
                                            Blending = BlendingParameters.Additive,
                                            Font = OsuFont.Default.With(size: ValueFontSize),
                                        },
                                        maxValueText = new OsuSpriteText
                                        {
                                            Anchor = Anchor.BottomLeft,
                                            Origin = Anchor.BottomLeft,
                                            Font = OsuFont.Default.With(size: MaxValueFontSize),
                                            Blending = BlendingParameters.Additive,
                                            Margin = new MarginPadding { Bottom = 2 },
                                        },
                                    ],
                                },
                            ],
                        },
                        hoverLayer = new HoverLayer(),
                        cellAppearSample = new DrawableSample(audio.Samples.Get(@"UI/item-swap"))
                        {
                            Balance = { Value = -OsuGameBase.SFX_STEREO_STRENGTH },
                            Frequency = { Value = 1.25f },
                        }
                    ]
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                updateState();
            }

            private void updateState()
            {
                valueText.Text = value;
                maxValueText.Text = maxValue == null ? default : LocalisableString.Interpolate($"/ {maxValue}");

                if (AccentColour != null)
                {
                    hoverLayer.Colour = AccentColour.Value.MultiplyAlpha(0.2f);

                    backgroundBox.Colour = Interpolation.ValueAt(0.01, (ColourInfo)colourProvider.Background5, AccentColour.Value, 0, 1);
                    border.BorderThickness = 2;
                    border.BorderColour = AccentColour.Value;
                    captionText.Colour = valueText.Colour = maxValueText.Colour = ColourInfo.GradientVertical(AccentColour.Value.TopLeft, AccentColour.Value.BottomRight);
                }
                else
                {
                    hoverLayer.Colour = new Color4(255, 255, 255, 40);
                    backgroundBox.Colour = colourProvider.Background5;
                    border.BorderThickness = 0;
                    captionText.Colour = colourProvider.Content1;
                    valueText.Colour = maxValueText.Colour = ArgonTotalScorePanel.TEXT_GRADIENT;
                }
            }

            public LocalisableString TooltipText { get; set; }

            public double StartAnimating(double startTime)
            {
                const float offset = 20;

                content.FadeOut()
                       .MoveToOffset(new Vector2(-offset, 0));

                using (BeginAbsoluteSequence(startTime))
                {
                    content.FadeIn(cell_fade_in_time, Easing.OutQuint)
                           .MoveToOffset(new Vector2(offset, 0), cell_fade_in_time, Easing.OutElasticQuarter);

                    Schedule(() =>
                    {
                        if (cellAppearSample == null) return;

                        cellAppearSample.Frequency.Value += RNG.NextDouble(-0.25f, 0.25f);
                        cellAppearSample.Play();
                    });
                    return content.LatestTransformEndTime;
                }
            }

            public void FinishAnimating()
            {
                content.FinishTransforms();
            }
        }

        public partial class ModCell : CompositeDrawable
        {
            public ModDisplay ModDisplay { get; private set; } = null!;

            private Container content = null!;

            private DrawableSample? cellAppearSample;

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider, AudioManager audio)
            {
                // constant height ensures correctness of transition playback
                // (no jumps from sudden autosize adjustments once components become present)
                Height = 70;
                Shear = -OsuGame.SHEAR;
                Padding = new MarginPadding { Right = 5, };
                AutoSizeAxes = Axes.X;

                InternalChild = content = new Container
                {
                    AutoSizeAxes = Axes.Both,
                    Shear = OsuGame.SHEAR,
                    Masking = true,
                    EdgeEffect = ArgonBeatmapInfoPanel.CreateShadowEdgeEffect(),
                    CornerRadius = ShearedButton.CORNER_RADIUS,
                    Children =
                    [
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colourProvider.Background5,
                        },
                        new FillFlowContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Direction = FillDirection.Vertical,
                            Shear = -OsuGame.SHEAR,
                            Padding = new MarginPadding
                            {
                                Horizontal = 7,
                                Vertical = 5,
                            },
                            Children =
                            [
                                new OsuSpriteText
                                {
                                    Text = BeatmapsetsStrings.ShowScoreboardHeadersMods.ToUpper(),
                                    Font = OsuFont.Default.With(size: 16, weight: FontWeight.Bold),
                                },
                                ModDisplay = new ModDisplay
                                {
                                    Scale = new Vector2(0.8f),
                                    ShowExtendedInformation = true,
                                    ExpansionMode = ExpansionMode.AlwaysExpanded
                                }
                            ],
                        },
                        new HoverLayer(),
                        cellAppearSample = new DrawableSample(audio.Samples.Get(@"UI/item-swap"))
                        {
                            Balance = { Value = -OsuGameBase.SFX_STEREO_STRENGTH },
                            Frequency = { Value = 1.25f },
                        }
                    ]
                };
            }

            public double StartAnimating(double startTime)
            {
                const float offset = 20;

                content.FadeOut()
                       .MoveToOffset(new Vector2(-offset, 0));

                using (BeginAbsoluteSequence(startTime))
                {
                    content.FadeIn(cell_fade_in_time, Easing.OutQuint)
                           .MoveToOffset(new Vector2(offset, 0), cell_fade_in_time, Easing.OutElasticQuarter);

                    Schedule(() =>
                    {
                        cellAppearSample?.Frequency.Value += RNG.NextDouble(-0.25f, 0.25f);
                        cellAppearSample?.Play();
                    });

                    return content.LatestTransformEndTime;
                }
            }

            public void FinishAnimating()
            {
                content.FinishTransforms();
            }
        }

        private partial class HoverLayer : CompositeDrawable
        {
            private Drawable hoverLayer = null!;

            public HoverLayer()
            {
                Colour = new Color4(255, 255, 255, 40);
                RelativeSizeAxes = Axes.Both;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                AddInternal(hoverLayer = new Box
                {
                    Alpha = 0,
                    RelativeSizeAxes = Axes.Both,
                    Blending = BlendingParameters.Additive,
                });
            }

            protected override bool OnHover(HoverEvent e)
            {
                hoverLayer.FadeIn(300, Easing.OutQuint).Then().FadeTo(0.8f, 2000, Easing.In);
                return base.OnHover(e);
            }

            protected override void OnHoverLost(HoverLostEvent e)
            {
                hoverLayer.FadeTo(0, 300, Easing.Out);
                base.OnHoverLost(e);
            }
        }
    }
}
