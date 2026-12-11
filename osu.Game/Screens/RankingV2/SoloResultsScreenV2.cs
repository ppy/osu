// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Layout;
using osu.Framework.Screens;
using osu.Framework.Threading;
using osu.Game.Extensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Skinning;

namespace osu.Game.Screens.RankingV2
{
    public partial class SoloResultsScreenV2 : ScreenWithBeatmapBackground, IResultsScreenV2
    {
        public override bool DisallowExternalBeatmapRulesetChanges => true;

        public override bool? AllowGlobalTrackControl => true;

        public bool AllowRetry { get; init; }

        public bool AllowWatchingReplay { get; init; } = true;

        public bool IsLocalPlay { get; init; }

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        private readonly IBindable<ScoreBasedUserStatisticsUpdate?> latestStatisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached(typeof(IBindable<ScoreBasedUserStatisticsUpdate?>))]
        private readonly Bindable<ScoreBasedUserStatisticsUpdate?> displayedStatisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private Player? player { get; set; }

        [Resolved]
        private OsuGame? game { get; set; }

        private readonly Bindable<ExtendedResultsView?> activeExtendedView = new Bindable<ExtendedResultsView?>();
        private readonly LayoutValue drawSizeLayout;

        private UserTrackingScrollContainer scroll = null!;

        private SkinnableContainer mainScreen = null!;

        private Container extendedView = null!;
        private Drawable extendedScreenHeightEnforcer = null!;
        private Drawable ranking = null!;
        private Drawable moreStatistics = null!;
        private Drawable catalogue = null!;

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
                            mainScreen = new SkinnableContainer(new GlobalSkinnableContainerLookup(GlobalSkinnableContainers.Results))
                            {
                                RelativeSizeAxes = Axes.X,
                                // set so that child components can load themselves fully
                                // even when the entire container is hidden
                                AlwaysPresent = true,
                            },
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

            return base.OnExiting(e);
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
            // `SkinnableModDisplay` binds to the global mods bindable to read mods to display
            // setting it here seems less bad than adjusting that component to receive an `IScoreInfo` and magically decide what to show.
            var ruleset = score.Value.Ruleset.CreateInstance();
            Mods.Value = score.Value.Mods.Select(m => m.ToMod(ruleset)).ToArray();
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

        #region Operations

        public void PerformRetry()
        {
            player?.Restart(true);
        }

        public void WatchReplay()
        {
            // TODO: This only works if the score is locally available.
            // If it's not (e.g. viewed from global leaderboard), this is a no-op.
            // Instead it should start downloading the replay, post a notification about it, and then present the score once done.
            game?.PresentScore(score.Value, ScorePresentType.Gameplay);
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
            {
                yield return new ShearedButtonWithIcon
                {
                    Width = 150,
                    Text = ResultsScreenStrings.WatchReplayFooterButtonText,
                    Icon = OsuIcon.Reel,
                    Action = WatchReplay,
                    DarkerColour = colours.Lime3,
                    LighterColour = colours.Lime4,
                };
            }

            if (AllowRetry)
            {
                yield return new ShearedButtonWithIcon
                {
                    Width = 150,
                    Text = ResultsScreenStrings.PlayAgainFooterButtonText,
                    Icon = OsuIcon.ArrowCycle,
                    Action = PerformRetry,
                    DarkerColour = colours.Blue3,
                    LighterColour = colours.Blue4,
                };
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
    }
}
