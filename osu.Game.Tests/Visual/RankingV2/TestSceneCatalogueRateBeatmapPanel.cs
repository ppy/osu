// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Beatmaps;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Catalogue;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneCatalogueRateBeatmapPanel : OsuTestScene
    {
        [Cached(typeof(IBindable<IScoreInfo>))]
        private Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        [Test]
        public void WithoutInitialRating()
        {
            AddStep("set up request handling", () =>
            {
                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    switch (req)
                    {
                        case PostBeatmapFavouriteRequest:
                        case RateBeatmapSetRequest:
                            Scheduler.AddDelayed(req.TriggerSuccess, 500);
                            return true;

                        case GetBeatmapSetRatingRequest getBeatmapSetRatingRequest:
                            Scheduler.AddDelayed(() =>
                            {
                                getBeatmapSetRatingRequest.TriggerSuccess(new APIBeatmapSetRating
                                {
                                    UserRating = null,
                                    TotalRating = 4,
                                });
                            }, 500);
                            return true;
                    }

                    return false;
                };
            });
            AddStep("set up score", () => score.Value = TestResources.CreateTestScoreInfo());

            AddStep("create content", () => Child = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Width = 0.6f,
                Child = new RateBeatmapPanel(),
            });
        }

        [Test]
        public void WithInitialRating()
        {
            AddStep("set up request handling", () =>
            {
                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    switch (req)
                    {
                        case PostBeatmapFavouriteRequest:
                        case RateBeatmapSetRequest:
                            Scheduler.AddDelayed(req.TriggerSuccess, 500);
                            return true;

                        case GetBeatmapSetRatingRequest getBeatmapSetRatingRequest:
                            Scheduler.AddDelayed(() =>
                            {
                                getBeatmapSetRatingRequest.TriggerSuccess(new APIBeatmapSetRating
                                {
                                    UserRating = 8,
                                    TotalRating = 4,
                                });
                            }, 500);
                            return true;
                    }

                    return false;
                };
            });
            AddStep("set up score", () => score.Value = TestResources.CreateTestScoreInfo());

            AddStep("create content", () => Child = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Width = 0.6f,
                Child = new RateBeatmapPanel(),
            });
        }

        [Test]
        public void CannotBeRated()
        {
            AddStep("set up request handling", () =>
            {
                ((DummyAPIAccess)API).HandleRequest = req =>
                {
                    switch (req)
                    {
                        case PostBeatmapFavouriteRequest:
                        case RateBeatmapSetRequest:
                            Scheduler.AddDelayed(req.TriggerSuccess, 500);
                            return true;

                        case GetBeatmapSetRatingRequest getBeatmapSetRatingRequest:
                            Scheduler.AddDelayed(() =>
                            {
                                getBeatmapSetRatingRequest.TriggerSuccess(new APIBeatmapSetRating
                                {
                                    DisallowRatingReason = "You cannot rate a beatmap set you are involved with."
                                });
                            }, 500);
                            return true;
                    }

                    return false;
                };
            });
            AddStep("set up score", () => score.Value = TestResources.CreateTestScoreInfo());

            AddStep("create content", () => Child = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Width = 0.6f,
                Child = new RateBeatmapPanel(),
            });
        }

        [Test]
        public void Offline()
        {
            AddStep("set up score", () => score.Value = TestResources.CreateTestScoreInfo(new BeatmapInfo()));

            AddStep("create content", () => Child = new Container
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Width = 0.6f,
                Child = new RateBeatmapPanel(),
            });
        }
    }
}
