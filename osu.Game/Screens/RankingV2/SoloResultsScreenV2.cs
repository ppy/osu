// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Layout;
using osu.Framework.Logging;
using osu.Framework.Screens;
using osu.Framework.Threading;
using osu.Game.Audio;
using osu.Game.Beatmaps;
using osu.Game.Extensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.UI;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.Leaderboards;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Skinning;
using osu.Game.Utils;

namespace osu.Game.Screens.RankingV2
{
    public partial class SoloResultsScreenV2 : ScreenWithBeatmapBackground, IResultsScreenV2, ISamplePlaybackDisabler
    {
        public override bool DisallowExternalBeatmapRulesetChanges => true;

        public override bool? AllowGlobalTrackControl => true;

        public override bool HideOverlaysOnEnter => true;

        public IBindable<bool> SamplePlaybackDisabled => samplePlaybackDisabled;
        private readonly Bindable<bool> samplePlaybackDisabled = new BindableBool();

        public bool CanRetry { get; init; }

        public bool AllowWatchingReplay { get; init; } = true;

        public IBindable<bool> CanWatchReplay => canWatchReplay;
        private readonly Bindable<bool> canWatchReplay = new BindableBool();

        public bool IsLocalPlay { get; init; }

        [Cached(typeof(OverlayColourProvider))]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        private readonly IBindable<ScoreBasedUserStatisticsUpdate?> latestStatisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached(typeof(IBindable<ScoreBasedUserStatisticsUpdate?>))]
        private readonly Bindable<ScoreBasedUserStatisticsUpdate?> displayedStatisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached(typeof(IBindable<StarDifficulty>))]
        private readonly Bindable<StarDifficulty> starDifficulty = new Bindable<StarDifficulty>();

        [Cached(typeof(IBindable<PerformanceBreakdown?>))]
        private readonly Bindable<PerformanceBreakdown?> performanceBreakdown = new Bindable<PerformanceBreakdown?>();

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private BeatmapDifficultyCache difficultyCache { get; set; } = null!;

        [Resolved]
        private Player? player { get; set; }

        private readonly Bindable<ExtendedResultsView?> activeExtendedView = new Bindable<ExtendedResultsView?>();
        private readonly LayoutValue drawSizeLayout;

        private UserTrackingScrollContainer scroll = null!;

        private SkinnableContainer mainScreen = null!;

        private Container extendedView = null!;
        private Drawable extendedScreenHeightEnforcer = null!;
        private Drawable ranking = null!;
        private Drawable moreStatistics = null!;
        private Drawable catalogue = null!;

        private CancellationTokenSource? difficultyCancellation;

        private ResultsReplayHandler? replayHandler;

        private double? animationEndTime;

        public SoloResultsScreenV2(IScoreInfo score)
        {
            this.score.Value = score;

            AddLayout(drawSizeLayout = new LayoutValue(Invalidation.DrawSize));
        }

        [BackgroundDependencyLoader]
        private void load(UserStatisticsWatcher? userStatisticsWatcher)
        {
            InternalChildren =
            [
                scroll = new UserTrackingScrollContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Child = new FillFlowContainer
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Children =
                        [
                            mainScreen = new SkinnableResultsContainer(),
                            extendedView = new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                AutoSizeEasing = Easing.OutQuint,
                                AutoSizeDuration = 300,
                                Padding = new MarginPadding
                                {
                                    Bottom = ScreenFooter.HEIGHT,
                                },
                                Children = new[]
                                {
                                    new Box
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Colour = Colour4.Black,
                                        Alpha = 0.6f,
                                    },
                                    extendedScreenHeightEnforcer = Empty(),
                                    ranking = new Container
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Child = new ScreenWhiteBox.UnderConstructionMessage(@"Ranking"),
                                        Alpha = 0,
                                    },
                                    moreStatistics = new MoreStatisticsView(),
                                    catalogue = new Container
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Child = new ScreenWhiteBox.UnderConstructionMessage(@"Catalogue"),
                                        Alpha = 0,
                                    },
                                },
                            }
                        ],
                    },
                },
            ];

            if (userStatisticsWatcher != null)
                latestStatisticsUpdate.BindTo(userStatisticsWatcher.LatestUpdate);

            if (AllowWatchingReplay)
            {
                AddInternal(replayHandler = new ResultsReplayHandler
                {
                    Score = { BindTarget = score },
                    CanWatchReplay = { BindTarget = canWatchReplay },
                });
            }

            if (CanRetry)
            {
                AddInternal(new HotkeyRetryOverlay
                {
                    Action = () => PerformRetry(quick: true),
                });
            }
        }

        public void StartAnimating()
        {
            if (!IsLoaded)
            {
                Scheduler.Add(StartAnimating);
                return;
            }

            if (!mainScreen.ComponentsLoaded)
            {
                // fade out the main screen so that the components don't flicker in mid-load
                mainScreen.Alpha = 0;
                Scheduler.Add(StartAnimating);
                return;
            }

            mainScreen.Alpha = 1;
            animationEndTime = mainScreen.StartAnimationSequence();
        }

        public void FinishAnimating()
        {
            mainScreen.FinishAnimationSequence();
            animationEndTime = null;
        }

        private ScheduledDelegate? postUserScrollCheck;

        private double scrolledSinceLastCheck;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateScore(), true);

            // To help the user out, automatically scroll to the relevant view once the user has scrolled enough on their own.
            scroll.UserScrolledByAmount += amount =>
            {
                scrolledSinceLastCheck += amount;
                postUserScrollCheck ??= Scheduler.AddDelayed(updateExtended, 50);

                void updateExtended()
                {
                    // Once we start to check, wait for a maximum change threshold before performing the final overriding scroll.
                    if (scroll.IsDragged || scrolledSinceLastCheck > 10)
                    {
                        scrolledSinceLastCheck = 0;
                        postUserScrollCheck?.Cancel();
                        postUserScrollCheck = Scheduler.AddDelayed(updateExtended, 100);
                        return;
                    }

                    // Finally, perform the scroll.
                    postUserScrollCheck = null;
                    scrolledSinceLastCheck = 0;

                    const double scroll_threshold = 100;

                    if (activeExtendedView.Value == null)
                        SetExtendedView(scroll.Current > scroll_threshold ? lastView : null);
                    else if (scroll.Current < DrawHeight)
                        SetExtendedView(scroll.Current < DrawHeight - scroll_threshold ? null : activeExtendedView.Value);
                }
            };

            mainScreen.OnComponentsLoaded += updateFooterContent;

            latestStatisticsUpdate.BindValueChanged(update =>
            {
                if (update.NewValue?.Score.MatchesOnlineID(score.Value) == true)
                    displayedStatisticsUpdate.Value = update.NewValue;
            }, true);
        }

        protected override void Update()
        {
            base.Update();

            if (!drawSizeLayout.IsValid)
            {
                // Scroll containers autosize their content along the scrolling axis.
                // The main screen and the subscreens here must occupy the full vertical height of the screen.
                // This creates a problem as the naive solution of specifying relative sizing along Y axis will result in zero height.
                // This does the height transfer manually instead to make work.
                mainScreen.Height = DrawHeight;
                extendedScreenHeightEnforcer.Height = DrawHeight - ScreenFooter.HEIGHT;
                drawSizeLayout.Validate();
            }
        }

        private void updateScore()
        {
            var currentScore = score.Value;

            // `SkinnableModDisplay` binds to the global mods bindable to read mods to display
            // setting it here seems less bad than adjusting that component to receive an `IScoreInfo` and magically decide what to show.
            var ruleset = currentScore.Ruleset.CreateInstance();
            var mods = currentScore.Mods.Select(m => m.ToMod(ruleset)).ToArray();
            Mods.Value = mods;

            difficultyCancellation?.Cancel();
            difficultyCancellation = new CancellationTokenSource();

            Task.Run(() => computeDifficultyAndPerformance(currentScore, ruleset, mods, difficultyCancellation.Token))
                .ContinueWith(t => Schedule(() =>
                {
                    if (t.Exception != null)
                    {
                        Logger.Log($@"Difficulty calculation failed: {t.Exception}");
                        return;
                    }

                    var (difficulty, performance) = t.GetResultSafely();
                    starDifficulty.Value = difficulty ?? new StarDifficulty(currentScore.Beatmap!.StarRating, 0);
                    performanceBreakdown.Value = performance;
                }));
        }

        private async Task<(StarDifficulty? difficulty, PerformanceBreakdown? performance)> computeDifficultyAndPerformance(IScoreInfo score, Ruleset ruleset, Mod[] mods, CancellationToken cancellationToken)
        {
            var starsTask = difficultyCache.GetDifficultyAsync(score.Beatmap!, score.Ruleset, mods, cancellationToken).ConfigureAwait(false);
            if (await starsTask is not StarDifficulty stars)
                return (null, null);

            if (stars.DifficultyAttributes == null || stars.PerformanceAttributes == null)
                return (stars, null);

            var performanceCalculator = ruleset.CreatePerformanceCalculator();
            if (performanceCalculator == null)
                return (stars, null);

            var breakdown = new PerformanceBreakdown(
                await performanceCalculator.CalculateAsync(score, stars.DifficultyAttributes, cancellationToken).ConfigureAwait(false),
                stars.PerformanceAttributes);
            return (stars, breakdown);
        }

        public override bool OnBackButton()
        {
            if (Time.Current <= animationEndTime)
            {
                FinishAnimating();
                return true;
            }

            if (activeExtendedView.Value != null)
            {
                SetExtendedView(null);
                return true;
            }

            return base.OnBackButton();
        }

        public override void OnEntering(ScreenTransitionEvent e)
        {
            this.FadeInFromZero(400, Easing.OutQuint);
            this.ScaleTo(1.01f).ScaleTo(1, 1000, Easing.OutQuint);

            base.OnEntering(e);
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            this.FadeOut(300, Easing.OutQuint);

            samplePlaybackDisabled.Value = true;
            return base.OnExiting(e);
        }

        #region Operations

        public void PerformRetry(bool quick)
        {
            if (!this.IsCurrentScreen())
                return;

            player?.Restart(quick);
        }

        public void WatchReplay()
        {
            if (!this.IsCurrentScreen())
                return;

            replayHandler?.WatchReplay(automaticallyWatchAfterDownload: true);
        }

        #endregion

        #region Footer management

        Bindable<ScreenFooterContent?> IResultsScreenV2.FooterContent => FooterContent;

        public ScreenFooterContent CreateFooterContent()
        {
            return ScreenFooterContent.Argon(
                leftButtons: () => CreateLeftButtons(colours),
                rightButtons: createRightButtons);
        }

        public static IEnumerable<ScreenFooterButton> CreateLeftButtons(OsuColour colours) =>
        [
            new ResultsScreenFooterButton(ExtendedResultsView.Ranking)
            {
                Icon = OsuIcon.Ranking,
                Text = ResultsScreenStrings.RankingFooterButtonText,
                AccentColour = colours.Green1, // to match web ranking pages
            },
            new ResultsScreenFooterButton(ExtendedResultsView.MoreStatistics)
            {
                Icon = OsuIcon.Information,
                Text = ResultsScreenStrings.MoreStatisticsFooterButtonText,
                AccentColour = colours.Blue1, // to match web score pages
            },
            new ResultsScreenFooterButton(ExtendedResultsView.Catalogue)
            {
                Icon = OsuIcon.Folder,
                Text = ResultsScreenStrings.CatalogueFooterButtonText,
                AccentColour = colours.Blue1, // to match web beatmap pages
            },
        ];

        private IEnumerable<ShearedButton> createRightButtons()
        {
            // button widths mostly arbitrary, but chosen to ensure no overflows at 4:3 aspect ratio
            if (AllowWatchingReplay)
                yield return new FooterButtonWatchReplay();

            if (CanRetry)
            {
                yield return new ShearedButtonWithIcon
                {
                    Width = 150,
                    Text = ResultsScreenStrings.PlayAgainFooterButtonText,
                    Icon = OsuIcon.ArrowCycle,
                    Action = () => PerformRetry(quick: false),
                    DarkerColour = colours.Blue3,
                    LighterColour = colours.Blue4,
                };
            }
        }

        private partial class FooterButtonWatchReplay : ShearedButtonWithIcon
        {
            [Resolved]
            private IResultsScreenV2 results { get; set; } = null!;

            private readonly IBindable<bool> canWatchReplay = new BindableBool();

            public FooterButtonWatchReplay()
            {
                Width = 150;
                Text = ResultsScreenStrings.WatchReplayFooterButtonText;
                Icon = OsuIcon.Reel;
            }

            [BackgroundDependencyLoader]
            private void load(OsuColour colours)
            {
                DarkerColour = colours.Lime3;
                LighterColour = colours.Lime4;
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();

                canWatchReplay.BindTo(results.CanWatchReplay);
                canWatchReplay.BindValueChanged(_ => Action = canWatchReplay.Value ? results.WatchReplay : null, true);
            }
        }

        #endregion

        #region Transition management

        public IBindable<ExtendedResultsView?> ActiveExtendedView => activeExtendedView;

        /// <summary>
        /// Tracks the last extended view that the user has seen.
        /// Used to coordinate transitions.
        /// </summary>
        private ExtendedResultsView lastView = ExtendedResultsView.MoreStatistics;

        public void SetExtendedView(ExtendedResultsView? newView)
        {
            lastView = activeExtendedView.Value ?? lastView;

            if (newView == null)
            {
                scroll.ScrollTo(mainScreen);
            }
            else
            {
                scroll.ScrollTo(extendedView);

                if (lastView != newView)
                {
                    // If scrolling in from the main view, perform the fades instantly
                    // so that the old content isn't visible while the scroll down from main view occurs.
                    double duration = activeExtendedView.Value == null ? 0 : 300;
                    getExtendedView(lastView)?.FadeOut(duration, Easing.InOutQuint);
                    getExtendedView(newView).FadeIn(duration, Easing.InOutQuint);
                }
            }

            activeExtendedView.Value = newView;
            updateFooterContent();
        }

        private void updateFooterContent(Drawable? _ = null)
        {
            // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
            // in that case there's no need to manage the footer content.
            if (FooterContent.Disabled)
                return;

            FooterContent.Value = activeExtendedView.Value == null
                ? ScreenFooterContent.Legacy(showBackButton: true)
                : CreateFooterContent();
        }

        private Drawable? getExtendedView(ExtendedResultsView? view) => view switch
        {
            ExtendedResultsView.Ranking => ranking,
            ExtendedResultsView.MoreStatistics => moreStatistics,
            ExtendedResultsView.Catalogue => catalogue,
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(view), view, null),
        };

        #endregion

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            if (mainScreen.IsNotNull())
                mainScreen.OnComponentsLoaded -= updateFooterContent;
        }

        private partial class SkinnableResultsContainer : SkinnableContainer
        {
            public SkinnableResultsContainer()
                : base(new GlobalSkinnableContainerLookup(GlobalSkinnableContainers.Results))
            {
                RelativeSizeAxes = Axes.X;
                // set so that child components can load themselves fully
                // even when the entire container is hidden
                AlwaysPresent = true;
            }

            protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
                => new DependencyIsolationContainer(base.CreateChildDependencies(parent))
                {
                    BlockedTypes =
                    [
                        typeof(Player),
                        typeof(GameplayState),
                        typeof(ScoreProcessor),
                        typeof(HealthProcessor),
                        typeof(DrawableRuleset),
                        typeof(IGameplayClock),
                        typeof(IGameplayLeaderboardProvider),
                    ]
                };
        }
    }
}
