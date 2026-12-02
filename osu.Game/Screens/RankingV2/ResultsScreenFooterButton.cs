// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics.Containers;
using osu.Game.Screens.Footer;

namespace osu.Game.Screens.RankingV2
{
    public partial class ResultsScreenFooterButton : ScreenFooterButton
    {
        private readonly ExtendedResultsView boundView;
        private readonly IBindable<ExtendedResultsView?> currentView = new Bindable<ExtendedResultsView?>();

        [Resolved]
        private IResultsScreenV2? resultsScreenV2 { get; set; }

        public ResultsScreenFooterButton(ExtendedResultsView boundView)
        {
            this.boundView = boundView;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            if (resultsScreenV2 == null)
                return;

            currentView.BindTo(resultsScreenV2.ActiveExtendedView);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Action = () =>
            {
                if (currentView.Value != boundView)
                    resultsScreenV2?.SetExtendedView(boundView);
                else
                    resultsScreenV2?.SetExtendedView(null);
            };
            currentView.BindValueChanged(_ => OverlayState.Value = currentView.Value == boundView ? Visibility.Visible : Visibility.Hidden, true);
        }
    }
}
