// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Screens;
using osu.Game.Graphics;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Skinning;
using osuTK;

namespace osu.Game.Screens.RankingV2
{
    public partial class SoloResultsScreenV2 : ScreenWithBeatmapBackground, IResultsScreenV2
    {
        [Cached(typeof(IBindable<IScoreInfo>))]
        private Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [Cached(typeof(IBindable<ScoreBasedUserStatisticsUpdate?>))]
        private Bindable<ScoreBasedUserStatisticsUpdate?> statisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        private SkinnableContainer mainScreen = null!;

        private Container extendedView = null!;
        private Drawable ranking = null!;
        private Drawable moreStatistics = null!;
        private Drawable catalogue = null!;
        private readonly Bindable<ExtendedResultsView?> activeExtendedView = new Bindable<ExtendedResultsView?>();

        public SoloResultsScreenV2(IScoreInfo score)
        {
            this.score.Value = score;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren =
            [
                mainScreen = new SkinnableContainer(new GlobalSkinnableContainerLookup(GlobalSkinnableContainers.Results))
                {
                    RelativeSizeAxes = Axes.Both,
                },
                extendedView = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 0,
                    Children = new[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Colour4.Black,
                            Alpha = 0.6f,
                        },
                        ranking = new ScreenWhiteBox.UnderConstructionMessage(@"Ranking")
                        {
                            Alpha = 0,
                        },
                        moreStatistics = new MoreStatisticsView
                        {
                            Alpha = 0,
                        },
                        catalogue = new ScreenWhiteBox.UnderConstructionMessage(@"Catalogue")
                        {
                            Alpha = 0,
                        },
                    }
                }
            ];
        }

        public void StartAnimating() => mainScreen.StartAnimationSequence();

        public void FinishAnimating() => mainScreen.FinishAnimationSequence();

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => updateScore(), true);
        }

        private void updateScore()
        {
            // `SkinnableModDisplay` binds to the global mods bindable to read mods to display
            // setting it here seems less bad than adjusting that component to receive an `IScoreInfo` and magically decide what to show.
            var ruleset = score.Value.Ruleset.CreateInstance();
            Mods.Value = score.Value.Mods.Select(m => m.ToMod(ruleset)).ToArray();
        }

        public override bool OnExiting(ScreenExitEvent e)
        {
            if (ActiveExtendedView.Value != null)
            {
                SetExtendedView(null);
                return true;
            }

            return base.OnExiting(e);
        }

        #region IResultsScreenV2

        Bindable<ScreenFooterContent?> IResultsScreenV2.FooterContent => FooterContent;

        public IBindable<ExtendedResultsView?> ActiveExtendedView => activeExtendedView;

        public void SetExtendedView(ExtendedResultsView? newView, ResultsScreenTransition? customTransition = null)
        {
            if (newView == null)
            {
                (customTransition ?? defaultExtendedViewIn).Invoke(mainScreen, extendedView, FooterContent);
            }
            else
            {
                (customTransition ?? defaultExtendedViewOut).Invoke(mainScreen, extendedView, FooterContent);

                (ranking.Alpha, moreStatistics.Alpha, catalogue.Alpha) = newView switch
                {
                    ExtendedResultsView.Ranking => (1, 0, 0),
                    ExtendedResultsView.MoreStatistics => (0, 1, 0),
                    ExtendedResultsView.Catalogue => (0, 0, 1),
                    _ => throw new ArgumentOutOfRangeException(nameof(ActiveExtendedView), ActiveExtendedView.Value, null)
                };
            }

            activeExtendedView.Value = newView;
        }

        private void defaultExtendedViewIn(Drawable mainScreen, Drawable extendedView, Bindable<ScreenFooterContent> footerContent)
        {
            mainScreen.Anchor = mainScreen.Origin = Anchor.TopLeft;
            mainScreen.Position = Vector2.Zero;
            mainScreen.FadeIn(400, Easing.InOutQuint);

            extendedView.Anchor = extendedView.Origin = Anchor.TopLeft;
            extendedView.Position = Vector2.Zero;
            extendedView.FadeOut(400, Easing.InOutQuint);

            // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
            // in that case there's no need to manage the footer content.
            if (!footerContent.Disabled)
                footerContent.Value = ScreenFooterContent.Legacy(showBackButton: true);
        }

        private void defaultExtendedViewOut(Drawable mainScreen, Drawable extendedView, Bindable<ScreenFooterContent> footerContent)
        {
            mainScreen.Anchor = mainScreen.Origin = Anchor.TopLeft;
            mainScreen.Position = Vector2.Zero;
            mainScreen.FadeOut(400, Easing.InOutQuint);

            extendedView.Anchor = extendedView.Origin = Anchor.TopLeft;
            extendedView.Position = Vector2.Zero;
            extendedView.FadeIn(400, Easing.InOutQuint);

            // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
            // in that case there's no need to manage the footer content.
            if (!footerContent.Disabled && activeExtendedView.Value == null)
                footerContent.Value = ArgonResultsFooter.CreateFooterContent(colours);
        }

        #endregion
    }
}
