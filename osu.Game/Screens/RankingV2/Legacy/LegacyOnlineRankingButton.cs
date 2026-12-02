// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Input.Events;
using osu.Framework.Threading;
using osu.Game.Graphics;
using osu.Game.Localisation;
using osu.Game.Scoring;
using osu.Game.Screens.Footer;
using osu.Game.Screens.RankingV2.Argon;
using osu.Game.Skinning;
using osu.Game.Skinning.Components;
using osuTK;

namespace osu.Game.Screens.RankingV2.Legacy
{
    public partial class LegacyOnlineRankingButton : CompositeDrawable, ISerialisableDrawable
    {
        public bool CanBePlaced(IEnumerable<ISerialisableDrawable> components) => components.All(c => c is not ArgonResultsFooter && c is not LegacyOnlineRankingButton);
        public bool CanBeScaled(Axes _) => false;

        public override bool ReceivePositionalInputAt(Vector2 screenSpacePos) => true;

        [Resolved]
        private IResultsScreenV2? results { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        private readonly IBindable<ExtendedResultsView?> activeExtendedView = new Bindable<ExtendedResultsView?>();

        [BackgroundDependencyLoader]
        private void load(IBindable<IScoreInfo> _)
        {
            // just a dummy BDL that requires `IBindable<IScoreInfo>`
            // this is done so that this component doesn't show up on other skinnable screens
            AutoSizeAxes = Axes.Both;

            // https://github.com/peppy/osu-stable-reference/blob/6b3838c41c4b8005cadf7db0b503ae967776d9f9/osu!/GameModes/Ranking/Ranking.cs#L878
            InternalChild = new LegacyButton
            {
                AccentColour = Colour4.BlueViolet,
                Text = ResultsScreenStrings.LegacyOnlineRankingButtonText,
                Size = new Vector2(200, 30) * LegacySkin.STABLE_MAGIC_SCALE_FACTOR,
                Action = () => results?.SetExtendedView(ExtendedResultsView.MoreStatistics),
            };

            if (results != null)
                activeExtendedView.BindTo(results.ActiveExtendedView);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            activeExtendedView.BindValueChanged(val =>
            {
                if (val.NewValue == null)
                {
                    scrollDelta = null;
                    transitionCommitted = false;
                    cancelScroll = null;
                }
            });
        }

        #region ISerialisableDrawable

        public bool UsesFixedAnchor { get; set; }

        #endregion

        private Vector2? scrollDelta;
        private bool transitionCommitted;
        private ScheduledDelegate? cancelScroll;

        protected override bool OnScroll(ScrollEvent e)
        {
            scrollDelta = (scrollDelta ?? Vector2.Zero) + e.ScrollDelta;

            cancelScroll?.Cancel();
            cancelScroll = null;

            if (scrollDelta.Value.Y > 0)
            {
                cancelTransitionToDetails();
                return true;
            }

            if (scrollDelta.Value.Y == 0 || transitionCommitted)
                return false;

            if (scrollDelta.Value.Y < -15)
            {
                commitTransitionToDetails();
                return true;
            }

            startTransitionToDetails(new Vector2(0, scrollDelta.Value.Y * 20));
            cancelScroll = Scheduler.AddDelayed(cancelTransitionToDetails, 500);
            return true;
        }

        private void startTransitionToDetails(Vector2 delta)
        {
            results?.SetExtendedView(ExtendedResultsView.MoreStatistics, (main, details, _) =>
            {
                main.RelativePositionAxes = Axes.None;
                main.MoveTo(new Vector2(0, delta.Y));

                details.Alpha = 1;
                details.RelativePositionAxes = Axes.None;
                details.Anchor = Anchor.BottomCentre;
                details.Origin = Anchor.TopCentre;
                details.FadeIn()
                       .MoveTo(new Vector2(0, delta.Y));
            });
        }

        private void commitTransitionToDetails()
        {
            results?.SetExtendedView(ExtendedResultsView.MoreStatistics, (main, details, footerContent) =>
            {
                main.RelativePositionAxes = Axes.Y;
                main.MoveTo(new Vector2(0, -1), 1000, Easing.OutQuint)
                    .Then()
                    .FadeOut();

                details.Anchor = Anchor.BottomCentre;
                details.Origin = Anchor.TopCentre;
                details.RelativePositionAxes = Axes.Y;
                details.FadeIn()
                       .Then()
                       .MoveTo(new Vector2(0, -1), 1000, Easing.OutQuint);

                // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
                // in that case there's no need to manage the footer content.
                if (!footerContent.Disabled)
                    footerContent.Value = ArgonResultsFooter.CreateFooterContent(colours);

                transitionCommitted = true;
                scrollDelta = null;
            });
        }

        private void cancelTransitionToDetails()
        {
            results?.SetExtendedView(null, (main, details, footerContent) =>
            {
                main.FadeIn()
                    .MoveTo(Vector2.Zero, 1000, Easing.OutQuint);

                details.MoveTo(Vector2.Zero, 1000, Easing.OutQuint)
                       .Then()
                       .FadeOut();

                transitionCommitted = false;
                scrollDelta = null;

                // if `ArgonResultsFooter` is present in `mainScreen` as a skinnable, it'll have taken out a lease on `FooterContent`.
                // in that case there's no need to manage the footer content.
                if (!footerContent.Disabled)
                    footerContent.Value = ScreenFooterContent.Legacy(showBackButton: true);
            });
        }
    }
}
