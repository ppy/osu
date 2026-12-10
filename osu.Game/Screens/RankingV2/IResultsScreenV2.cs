// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Game.Screens.Footer;

namespace osu.Game.Screens.RankingV2
{
    /// <summary>
    /// Common interface for results screen implementations.
    /// </summary>
    [Cached]
    public interface IResultsScreenV2
    {
        /// <summary>
        /// The currently visible footer content.
        /// </summary>
        Bindable<ScreenFooterContent?> FooterContent { get; }

        ScreenFooterContent CreateFooterContent();

        /// <summary>
        /// The currently visible extended view.
        /// Mutable via <see cref="SetExtendedView"/>.
        /// </summary>
        IBindable<ExtendedResultsView?> ActiveExtendedView { get; }

        /// <summary>
        /// Sets the currently visible extended view to <see paramref="newView"/>.
        /// </summary>
        void SetExtendedView(ExtendedResultsView? newView);

        /// <summary>
        /// Whether the user can retry the beatmap from the results screen.
        /// </summary>
        bool AllowRetry { get; }

        /// <summary>
        /// Starts another gameplay session using the current beatmap and mods.
        /// Will only have an effect if <see cref="AllowRetry"/> is true.
        /// </summary>
        void PerformRetry();

        /// <summary>
        /// Whether the user can watch the replay of the completed play from the results screen.
        /// </summary>
        bool AllowWatchingReplay { get; }

        /// <summary>
        /// Starts watching the replay associated with this score.
        /// Will only have an effect if <see cref="AllowWatchingReplay"/> is true.
        /// </summary>
        void WatchReplay();

        /// <summary>
        /// Whether the provided score is for a local user's play.
        /// This will trigger elements like the user's overall statistics to display.
        /// </summary>
        bool IsLocalPlay { get; }
    }
}
