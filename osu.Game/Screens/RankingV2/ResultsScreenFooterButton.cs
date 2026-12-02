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
        private readonly Bindable<ExtendedResultsView?> currentView = new Bindable<ExtendedResultsView?>();

        public ResultsScreenFooterButton(ExtendedResultsView boundView)
        {
            this.boundView = boundView;
        }

        [BackgroundDependencyLoader]
        private void load(IResultsScreenV2? resultsScreenV2)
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
                    currentView.Value = boundView;
                else
                    currentView.Value = null;
            };
            currentView.BindValueChanged(_ => OverlayState.Value = currentView.Value == boundView ? Visibility.Visible : Visibility.Hidden, true);
        }
    }
}
