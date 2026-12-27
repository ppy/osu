// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Graphics.Textures;
using osu.Framework.Localisation;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Online.API;
using osu.Game.Overlays;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Skinning;
using osuTK;
using Realms;

namespace osu.Game.Screens.RankingV2.Argon
{
    public partial class ArgonTotalScorePanel : CompositeDrawable, ISerialisableDrawable, IAnimatableSkinnable
    {
        [SettingSource(typeof(SkinnableComponentStrings), nameof(SkinnableComponentStrings.TextAnimation), nameof(SkinnableComponentStrings.TextAnimationDescription))]
        public BindableBool AnimateOnHighScore { get; } = new BindableBool(true);

        public static readonly ColourInfo TEXT_GRADIENT = ColourInfo.GradientVertical(Colour4.White, Colour4.FromHex(@"B2E5FE"));

        public static readonly ColourInfo PERFECT_GRADIENT = new ColourInfo
        {
            TopLeft = Colour4.FromHex(@"00FFAA"),
            TopRight = Colour4.FromHex(@"7CF6FF"),
            BottomLeft = Colour4.FromHex(@"7CF6FF"),
            BottomRight = Colour4.FromHex(@"FF9AD7"),
        };

        private Container scoreContainer = null!;
        private Drawable perfectIndicator = null!;
        private Container personalBestIndicator = null!;
        private Box personalBestFlash = null!;
        private TotalScoreCounter totalScoreText = null!;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        private Bindable<ScoringMode> scoringMode { get; } = new Bindable<ScoringMode>();

        private DrawableSample? popInSample;
        private DrawableSample? perfectSample;

        public ArgonTotalScorePanel()
        {
            // default size specifications must reside in constructor specifically so that users can customise them
            // putting them in BDL will lead to user values getting overridden by defaults
            Width = ArgonBeatmapInfoPanel.WIDTH * 1.3f;
            Height = 115;
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, OsuConfigManager configManager, AudioManager audio)
        {
            InternalChildren =
            [
                scoreContainer = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Shear = OsuGame.SHEAR,
                    CornerRadius = ShearedButton.CORNER_RADIUS,
                    Masking = true,
                    EdgeEffect = ArgonBeatmapInfoPanel.CreateShadowEdgeEffect(),
                    Children =
                    [
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colourProvider.Background5.Opacity(0.98f),
                        },
                        new FillFlowContainer
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            Direction = FillDirection.Horizontal,
                            Padding = new MarginPadding
                            {
                                Vertical = 15,
                                Right = 30,
                            },
                            Spacing = new Vector2(20),
                            Shear = -OsuGame.SHEAR,
                            Anchor = Anchor.CentreRight,
                            Origin = Anchor.CentreRight,
                            Children =
                            [
                                new Container
                                {
                                    Anchor = Anchor.CentreRight,
                                    Origin = Anchor.CentreRight,
                                    Size = new Vector2(65),
                                    Child = perfectIndicator = new PerfectIndicator()
                                },
                                totalScoreText = new TotalScoreCounter
                                {
                                    Anchor = Anchor.CentreRight,
                                    Origin = Anchor.CentreRight,
                                },
                            ],
                        },
                    ],
                },
                personalBestIndicator = new Container
                {
                    AutoSizeAxes = Axes.Both,
                    Origin = Anchor.Centre,
                    RelativeAnchorPosition = new Vector2(0.95f, 0),
                    Shear = OsuGame.SHEAR,
                    CornerRadius = ShearedButton.CORNER_RADIUS,
                    Masking = true,
                    EdgeEffect = ArgonBeatmapInfoPanel.CreateShadowEdgeEffect(),
                    Children =
                    [
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = ColourInfo.GradientVertical(Colour4.FromHex(@"#FFE7A8"), Colour4.FromHex(@"#FFB800")),
                        },
                        new OsuSpriteText
                        {
                            Colour = colourProvider.Background5,
                            Text = ResultsScreenStrings.PersonalBest.ToUpper(),
                            UseFullGlyphHeight = false,
                            Spacing = new Vector2(1.5f),
                            Font = OsuFont.Style.Body.With(weight: FontWeight.Bold),
                            Shear = -OsuGame.SHEAR,
                            Margin = new MarginPadding
                            {
                                Horizontal = 12,
                                Vertical = 6,
                            }
                        },
                        personalBestFlash = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Colour4.White,
                            Alpha = 0,
                            Blending = BlendingParameters.Additive,
                        },
                    ],
                },
                popInSample = new DrawableSample(audio.Samples.Get(@"Results/V2/rank-swoosh-in"))
                {
                    Balance = { Value = -OsuGameBase.SFX_STEREO_STRENGTH },
                    Frequency = { Value = 1.5f },
                    Volume = { Value = 1.25f },
                },
                perfectSample = new DrawableSample(audio.Samples.Get(@"UI/bss-complete"))
                {
                    Frequency = { Value = 3f },
                },
            ];

            configManager.BindWith(OsuSetting.ScoreDisplayMode, scoringMode);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateState());
            scoringMode.BindValueChanged(_ => updateState(), true);

            AnimateOnHighScore.BindValueChanged(animate => totalScoreText.PlayAnimation = animate.NewValue, true);
        }

        private void updateState()
        {
            // keep the size of the total score text manageable when classic scoring mode is enabled
            // 7 digits is the assumed maximum for standardised - scale any longer score totals proportionally
            long displayScore = score.Value.GetDisplayScore(scoringMode.Value);
            int scoreDigits = (int)Math.Ceiling(Math.Log10(displayScore));
            totalScoreText.SetCountWithoutRolling(displayScore);
            totalScoreText.Scale = new Vector2(7f / Math.Max(7, scoreDigits));

            perfectIndicator.Alpha = score.Value.IsPerfect() ? 1 : 0;
            personalBestIndicator.Alpha = isScorePersonalBest(score.Value) ? 1 : 0;
        }

        private bool isScorePersonalBest(IScoreInfo newScore)
        {
            if (newScore.Beatmap == null)
                return false;

            if (api.LocalUser.Value.OnlineID > 0 && !newScore.User.MatchesOnlineID(api.LocalUser.Value))
                return false;

            var personalBest = realm.Run(r =>
                r.GetAllLocalScoresForUser(api.LocalUser.Value.Id)
                 .Filter($@"{nameof(ScoreInfo.BeatmapInfo)}.{nameof(BeatmapInfo.OnlineID)} == $0", newScore.Beatmap.OnlineID)
                 .AsEnumerable()
                 .OrderByDescending(score => score.TotalScore)
                 .ThenBy(score => score.Date)
                 .FirstOrDefault());

            return newScore.MatchesOnlineID(personalBest) || (newScore is ScoreInfo localScore && localScore.Equals(personalBest));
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
            const double transition_duration = 500;

            FinishAnimating();

            scoreContainer.FadeOut()
                          .MoveToOffset(new Vector2(-50, 0));

            double latestTransformEndTime = startTime - ArgonScoreRankDisplay.TRANSITION_OVERLAP;

            using (BeginAbsoluteSequence(latestTransformEndTime))
            {
                scoreContainer.FadeIn(transition_duration, Easing.OutQuint)
                              .MoveToOffset(new Vector2(50, 0), transition_duration, Easing.OutQuint);
                totalScoreText.ResetCount();

                totalScoreText.Current.Value = score.Value.GetDisplayScore(scoringMode.Value);
                latestTransformEndTime = totalScoreText.LatestTransformEndTime;

                Schedule(() => popInSample?.Play());
            }

            if (score.Value.MaxCombo == score.Value.GetMaximumAchievableCombo())
            {
                perfectIndicator.FadeOut()
                                .ScaleTo(new Vector2(0.7f));

                using (BeginAbsoluteSequence(latestTransformEndTime - 650))
                {
                    perfectIndicator.FadeIn(150, Easing.OutQuint)
                                    .ScaleTo(Vector2.One, 750, Easing.OutElasticHalf);

                    latestTransformEndTime = perfectIndicator.LatestTransformEndTime;

                    perfectIndicator.FlashColour(Colour4.White, 1000, Easing.OutSine);

                    Schedule(() => perfectSample?.Play());
                }
            }
            else
            {
                perfectIndicator.FadeOut()
                                .RotateTo(0)
                                .ScaleTo(Vector2.One);
            }

            if (isScorePersonalBest(score.Value))
            {
                personalBestIndicator.FadeOut()
                                     .ScaleTo(new Vector2(1.6f));

                using (BeginAbsoluteSequence(latestTransformEndTime - 250))
                {
                    personalBestIndicator.FadeIn(400, Easing.OutQuint)
                                         .ScaleTo(Vector2.One, 400, Easing.In);
                    personalBestFlash
                        .Delay(400)
                        .FadeOutFromOne(2600, Easing.OutQuint);

                    latestTransformEndTime = personalBestIndicator.LatestTransformEndTime;
                }
            }
            else
            {
                personalBestIndicator.FadeOut()
                                     .ScaleTo(Vector2.One);
            }

            return latestTransformEndTime;
        }

        public void FinishAnimating()
        {
            scoreContainer.FinishTransforms();
            perfectIndicator.FinishTransforms();
            personalBestIndicator.FinishTransforms();
            personalBestFlash.FinishTransforms();
            totalScoreText.StopRolling();
        }

        #endregion

        private partial class PerfectIndicator : CompositeDrawable
        {
            private Sprite star = null!;
            private Sprite sparkle = null!;
            private Sprite textAdditive = null!;

            [BackgroundDependencyLoader]
            private void load(TextureStore textures)
            {
                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;

                Size = new Vector2(75);

                Colour = PERFECT_GRADIENT;

                InternalChildren = new Drawable[]
                {
                    star = new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Texture = textures.Get(@"Icons/Ranking/perfect-star"),
                    },
                    sparkle = new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Texture = textures.Get(@"Icons/Ranking/perfect-sparkle"),
                    },
                    new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Texture = textures.Get(@"Icons/Ranking/perfect-text"),
                    },
                    textAdditive = new Sprite
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                        Blending = BlendingParameters.Additive,
                        Texture = textures.Get(@"Icons/Ranking/perfect-text"),
                    },
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                sparkle.Spin(36000, RotationDirection.Clockwise);

                star.RotateTo(4).Then()
                    .RotateTo(-4, 2000, Easing.InOutSine).Then()
                    .RotateTo(4, 2000, Easing.InOutSine).Loop();

                textAdditive.FadeOut()
                            .FadeIn(150, Easing.OutQuint)
                            .Then()
                            .FadeOut(3000, Easing.OutQuint)
                            .Then()
                            .Delay(3000)
                            .Loop();
            }
        }

        public partial class TotalScoreCounter : RollingCounter<long>
        {
            public bool PlayAnimation { get; set; } = true;

            public const double ROLLING_DURATION = 3000;
            public const Easing ROLLING_EASING = Easing.OutPow10;

            protected override double RollingDuration => ROLLING_DURATION;

            protected override Easing RollingEasing => ROLLING_EASING;

            private JumpingSpriteText jumpingText = null!;

            private double sampleLastPlaybackTime;
            private DrawableSample? tickSample;

            [BackgroundDependencyLoader]
            private void load(AudioManager audio)
            {
                AddInternal(tickSample = new DrawableSample(audio.Samples.Get(@"Results/V2/score-tick"))
                {
                    Balance = { Value = -OsuGameBase.SFX_STEREO_STRENGTH },
                    Volume = { Value = 0.4f },
                });
            }

            protected override IHasText CreateText()
            {
                return jumpingText = new JumpingSpriteText
                {
                    Anchor = Anchor.CentreRight,
                    Origin = Anchor.CentreRight,
                    Colour = TEXT_GRADIENT,
                    Margin = new MarginPadding { Bottom = 15, },
                };
            }

            protected override void Update()
            {
                base.Update();

                // Arbitrary cutoff. Maybe should be grade based? But I think this is fine.
                // It's nice to have different flair be specific to the stat it's attached to.
                jumpingText.Jumping = PlayAnimation && Current.Value == DisplayedCount && Current.Value > 800_000;
            }

            protected override LocalisableString FormatCount(long count) => count.ToLocalisableString(@"N0");

            protected override void UpdateDisplay()
            {
                base.UpdateDisplay();

                if (Time.Current - sampleLastPlaybackTime <= 30)
                    return;

                tickSample?.Play();

                sampleLastPlaybackTime = Time.Current;
            }

            public partial class JumpingSpriteText : CompositeDrawable, IHasText
            {
                public bool Jumping { get; set; }

                private readonly Container<OsuSpriteText> flow;

                private LocalisableString text;
                private ILocalisedBindableString? bindableText;

                private readonly BeatSyncedContainer beatSync;

                private double lastJump;

                [Resolved]
                private LocalisationManager localisationManager { get; set; } = null!;

                private const double jump_spacing = 1400;
                private const double early_activation = 50;

                public LocalisableString Text
                {
                    get => text;
                    set
                    {
                        text = value;
                        Scheduler.AddOnce(updateText);
                    }
                }

                public JumpingSpriteText()
                {
                    AutoSizeAxes = Axes.Both;

                    InternalChildren = new Drawable[]
                    {
                        flow = new Container<OsuSpriteText>
                        {
                            AutoSizeAxes = Axes.X,
                            Height = 120,
                        },
                        beatSync = new BeatSyncedContainer
                        {
                            EarlyActivationMilliseconds = early_activation,
                            MinimumBeatLength = jump_spacing,
                        }
                    };
                }

                protected override void LoadComplete()
                {
                    base.LoadComplete();

                    beatSync.NewBeat += onNewBeat;

                    // Don't start jumping immediately after displaying.
                    lastJump = Time.Current;
                }

                private void updateText()
                {
                    bindableText?.UnbindAll();
                    bindableText = localisationManager.GetLocalisedBindableString(text);
                    bindableText.BindValueChanged(t =>
                    {
                        if (t.NewValue.Length == flow.Count)
                        {
                            // Optimised replace (avoid sprite text reconstruction).
                            for (int i = 0; i < t.NewValue.Length; i++)
                                flow[i].Text = t.NewValue[i].ToString();
                        }
                        else
                        {
                            flow.Clear();

                            float xPos = 0;

                            foreach (char s in t.NewValue)
                            {
                                flow.Add(new OsuSpriteText
                                {
                                    Text = s.ToString(),
                                    X = xPos,
                                    Font = new FontUsage(@"Torus-Light-Numeric", size: 120, fixedWidth: true),
                                });

                                // ballpark visually
                                xPos += s >= '0' && s <= '9' ? 60 : 16;
                            }
                        }
                    }, true);
                }

                private void onNewBeat()
                {
                    double now = Time.Current;

                    // Apply debounce here because `BeatSyncedContainer` may fire too often on beatmaps with many manual timing points.
                    if (Jumping && now - lastJump > jump_spacing - early_activation)
                    {
                        lastJump = now;
                        jump();
                    }
                }

                private void jump()
                {
                    for (int i = 0; i < flow.Count; i++)
                    {
                        flow[i]
                            .Delay(i * 40)
                            .MoveToY(-20, 200, Easing.OutSine)
                            .Then()
                            .MoveToY(0, 200, Easing.InSine);
                    }
                }
            }
        }
    }
}
