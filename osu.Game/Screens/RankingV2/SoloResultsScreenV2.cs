// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Shapes;
using osu.Game.Graphics;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.Play;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Skinning;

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

        private InputBlockingContainer extendedViews = null!;
        private Drawable ranking = null!;
        private Drawable moreStatistics = null!;
        private Drawable catalogue = null!;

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
                extendedViews = new InputBlockingContainer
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
            ActiveExtendedView.BindValueChanged(updateExtendedView, true);
        }

        private void updateScore()
        {
            // `SkinnableModDisplay` binds to the global mods bindable to read mods to display
            // setting it here seems less bad than adjusting that component to receive an `IScoreInfo` and magically decide what to show.
            var ruleset = score.Value.Ruleset.CreateInstance();
            Mods.Value = score.Value.Mods.Select(m => m.ToMod(ruleset)).ToArray();
        }

        private void updateExtendedView(ValueChangedEvent<ExtendedResultsView?> val)
        {
            if (val.NewValue == null)
            {
                mainScreen.FadeIn(400, Easing.InOutQuint);
                extendedViews.FadeOut(400, Easing.InOutQuint);

                // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
                // in that case there's no need to manage the footer content.
                if (!FooterContent.Disabled)
                    FooterContent.Value = ScreenFooterContent.Legacy(AllowUserExit);

                return;
            }

            mainScreen.FadeOut(400, Easing.InOutQuint);
            extendedViews.FadeIn(400, Easing.InOutQuint);

            (ranking.Alpha, moreStatistics.Alpha, catalogue.Alpha) = ActiveExtendedView.Value switch
            {
                ExtendedResultsView.Ranking => (1, 0, 0),
                ExtendedResultsView.MoreStatistics => (0, 1, 0),
                ExtendedResultsView.Catalogue => (0, 0, 1),
                _ => throw new ArgumentOutOfRangeException(nameof(ActiveExtendedView), ActiveExtendedView.Value, null)
            };

            if (!FooterContent.Disabled && val.OldValue == null)
                FooterContent.Value = ArgonResultsFooter.CreateFooterContent(colours);
        }

        #region IResultsScreenV2

        Bindable<ScreenFooterContent?> IResultsScreenV2.FooterContent => FooterContent;

        public Bindable<ExtendedResultsView?> ActiveExtendedView { get; } = new Bindable<ExtendedResultsView?>();

        #endregion
    }
}
