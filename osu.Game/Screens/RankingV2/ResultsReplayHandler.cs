// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Input.Bindings;
using osu.Framework.Input.Events;
using osu.Game.Input.Bindings;
using osu.Game.Localisation;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Overlays.Notifications;
using osu.Game.Scoring;

namespace osu.Game.Screens.RankingV2
{
    public partial class ResultsReplayHandler : CompositeComponent, IKeyBindingHandler<GlobalAction>
    {
        public readonly Bindable<bool> CanWatchReplay = new BindableBool();

        public readonly Bindable<IScoreInfo> Score = new Bindable<IScoreInfo>();

        private readonly Bindable<DownloadState> downloadState = new Bindable<DownloadState>();

        private ScoreDownloadTracker? downloadTracker;

        [Resolved]
        private ScoreModelDownloader scoreDownloader { get; set; } = null!;

        [Resolved]
        private ScoreManager scoreManager { get; set; } = null!;

        [Resolved]
        private OsuGame? game { get; set; }

        [Resolved]
        private INotificationOverlay? notifications { get; set; }

        protected override void LoadComplete()
        {
            Score.BindValueChanged(_ => onScoreChanged(), true);
            downloadState.BindValueChanged(_ => updateCanWatchReplay(), true);
        }

        private void onScoreChanged()
        {
            // An export or watch request may be pending from the last score.
            // Reset this to meet user expectations (a new score which has just been switched to shouldn't export)
            downloadState.UnbindEvents();

            downloadTracker?.RemoveAndDisposeImmediately();
            downloadTracker = null;
            downloadState.SetDefault();

            AddInternal(downloadTracker = new ScoreDownloadTracker(Score.Value)
            {
                State = { BindTarget = downloadState },
            });

            updateCanWatchReplay();
        }

        private void updateCanWatchReplay()
        {
            switch (downloadState.Value)
            {
                case DownloadState.Unknown:
                case DownloadState.NotDownloaded:
                default:
                    CanWatchReplay.Value = Score.Value?.IsReplayAvailable == true;
                    break;

                case DownloadState.Downloading:
                case DownloadState.Importing:
                    CanWatchReplay.Value = false;
                    break;

                case DownloadState.LocallyAvailable:
                    CanWatchReplay.Value = true;
                    break;
            }
        }

        public void WatchReplay(bool automaticallyWatchAfterDownload)
        {
            if (!CanWatchReplay.Value)
            {
                showNotAvailableNotification();
                return;
            }

            switch (downloadState.Value)
            {
                case DownloadState.LocallyAvailable:
                    game?.PresentScore(Score.Value, ScorePresentType.Gameplay);
                    break;

                case DownloadState.NotDownloaded:
                    scoreDownloader.Download(Score.Value);
                    if (automaticallyWatchAfterDownload)
                        downloadState.BindValueChanged(watchWhenReady, true);
                    break;
            }
        }

        public void ExportReplay()
        {
            if (!CanWatchReplay.Value)
            {
                showNotAvailableNotification();
                return;
            }

            switch (downloadState.Value)
            {
                case DownloadState.LocallyAvailable:
                    scoreManager.Export(Score.Value);
                    break;

                case DownloadState.NotDownloaded:
                    scoreDownloader.Download(Score.Value);
                    downloadState.BindValueChanged(exportWhenReady, true);
                    break;
            }
        }

        private void showNotAvailableNotification() =>
            notifications?.Post(new SimpleErrorNotification
            {
                Text = ResultsScreenStrings.NoAvailableReplay,
            });

        private void watchWhenReady(ValueChangedEvent<DownloadState> state)
        {
            if (state.NewValue != DownloadState.LocallyAvailable)
                return;

            game?.PresentScore(Score.Value, ScorePresentType.Gameplay);

            downloadState.ValueChanged -= watchWhenReady;
        }

        private void exportWhenReady(ValueChangedEvent<DownloadState> state)
        {
            if (state.NewValue != DownloadState.LocallyAvailable)
                return;

            scoreManager.Export(Score.Value);

            downloadState.ValueChanged -= exportWhenReady;
        }

        public bool OnPressed(KeyBindingPressEvent<GlobalAction> e)
        {
            if (e.Repeat)
                return false;

            switch (e.Action)
            {
                case GlobalAction.SaveReplay:
                    WatchReplay(automaticallyWatchAfterDownload: false);
                    return true;

                case GlobalAction.ExportReplay:
                    ExportReplay();
                    return true;
            }

            return false;
        }

        public void OnReleased(KeyBindingReleaseEvent<GlobalAction> e)
        {
        }
    }
}
