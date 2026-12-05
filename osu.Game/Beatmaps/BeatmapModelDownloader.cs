// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Bindables;
using osu.Framework.Graphics.Sprites;
using osu.Game.Database;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Overlays.Notifications;
using osu.Game.Screens.Select;

namespace osu.Game.Beatmaps
{
    public class BeatmapModelDownloader : ModelDownloader<BeatmapSetInfo, IBeatmapSetInfo>
    {
        private readonly BeatmapManager? beatmapManager;

        public readonly Bindable<bool> PreferNoVideo = new Bindable<bool>();

        public override ArchiveDownloadRequest<IBeatmapSetInfo>? GetExistingDownload(IBeatmapSetInfo model)
            => CurrentDownloads.Find(r => r.Model.OnlineID == model.OnlineID);

        public BeatmapModelDownloader(BeatmapManager beatmapImporter, IAPIProvider api)
            : base(beatmapImporter, api)
        {
            beatmapManager = beatmapImporter;
        }

        public virtual void Download(IBeatmapSetInfo model, bool isAutomaticDownload = false, bool? noVideoOverride = null)
        {
            if (PresentDialog != null)
            {
                BeatmapSetInfo? localModel = model as BeatmapSetInfo ?? beatmapManager?.QueryBeatmapSet(s => s.OnlineID == model.OnlineID)?.PerformRead(s => s.Detach());

                if (localModel?.Status == BeatmapOnlineStatus.LocallyModified)
                {
                    if (isAutomaticDownload)
                    {
                        PostNotification?.Invoke(new SimpleNotification
                        {
                            Text = "Automatic beatmap download was aborted because of local changes. Please check and start a manual download.",
                            Icon = FontAwesome.Solid.ExclamationTriangle,
                        });
                    }
                    else
                    {
                        PresentDialog(new UpdateLocalConfirmationDialog(() =>
                        {
                            Download(new DownloadBeatmapSetRequest(localModel, noVideoOverride ?? PreferNoVideo.Value), localModel);
                        }));
                    }

                    return;
                }
            }

            base.Download(new DownloadBeatmapSetRequest(model, noVideoOverride ?? PreferNoVideo.Value), null);
        }

        public void DownloadAsUpdate(BeatmapSetInfo originalModel) => Download(new DownloadBeatmapSetRequest(originalModel, PreferNoVideo.Value), originalModel);
    }
}
