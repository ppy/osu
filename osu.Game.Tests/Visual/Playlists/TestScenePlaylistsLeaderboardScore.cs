// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Utils;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Screens.OnlinePlay.Playlists;
using osu.Game.Screens.Select;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Visual.SongSelect;
using osu.Game.Users;
using osuTK;

namespace osu.Game.Tests.Visual.Playlists
{
    public partial class TestScenePlaylistsLeaderboardScore : SongSelectComponentsTestScene
    {
        [Cached]
        private OverlayColourProvider colourProvider { get; set; } = new OverlayColourProvider(OverlayColourScheme.Plum);

        private FillFlowContainer fillFlowContainer = null!;
        private OsuSpriteText drawWidthText = null!;

        protected override Anchor ComponentAnchor => Anchor.Centre;

        [BackgroundDependencyLoader]
        private void load()
        {
            Children = new Drawable[]
            {
                fillFlowContainer = new FillFlowContainer
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Spacing = new Vector2(0, 2),
                },
                drawWidthText = new OsuSpriteText(),
            };
        }

        [Test]
        public void TestBasic()
        {
            AddStep("create", () => fillFlowContainer.Children = createScores(getTestScores(), 5));
        }

        [Test]
        public void TestMaxAttempts()
        {
            AddStep("create", () => fillFlowContainer.Children = createScores(getTestScores(20), 5, 20));
        }

        [Test]
        public void TestManyUsers()
        {
            AddStep("create", () =>
            {
                APIUserScoreAggregate[] scores =
                [
                    .. getTestScores(20),
                    .. getTestScores(20),
                    .. getTestScores(20),
                    .. getTestScores(20),
                    .. getTestScores(20)
                ];

                double acc = 1;

                foreach (var s in scores)
                {
                    s.Accuracy = Math.Clamp(acc + RNG.NextDouble(-0.03, 0.03), 0, 1);
                    acc -= 0.01f;
                }

                fillFlowContainer.Children = createScores(scores, 5, 20);
            });
        }

        [Test]
        public void TestManyPlaylistItems()
        {
            createLeaderboard([
                new APIUserScoreAggregate
                {
                    Position = 5,
                    User = new APIUser
                    {
                        Username = @"User",
                        CoverUrl = TestResources.COVER_IMAGE_2,
                    },
                    Accuracy = 0.91f,
                    TotalAttempts = 150,
                    CompletedBeatmaps = 100,
                    TotalScore = RNG.Next(100_000_000, 200_000_000),
                },
            ], 100, 200);
        }

        protected override void UpdateAfterChildren()
        {
            base.UpdateAfterChildren();

            drawWidthText.Text = $"DrawWidth: {fillFlowContainer.DrawWidth}";
        }

        private PlaylistsLeaderboardScore[] createScores(APIUserScoreAggregate[] scores, int totalItems, int? maxAttempts = null) => scores.Select(s =>
        {
            BeatmapLeaderboardScore.HighlightType? highlightType = null;

            switch (s.User.Id)
            {
                case 2:
                    highlightType = BeatmapLeaderboardScore.HighlightType.Own;
                    break;

                case 1541390:
                    highlightType = BeatmapLeaderboardScore.HighlightType.Friend;
                    break;
            }

            return new PlaylistsLeaderboardScore(s)
            {
                Rank = s.Position,
                Highlight = highlightType,
                TotalItems = totalItems,
                MaxAttempts = maxAttempts,
            };
        }).ToArray();

        private void createLeaderboard(APIUserScoreAggregate[] scores, int totalItems, int? maxAttempts = null)
        {
            AddStep("create leaderboard", () => fillFlowContainer.Children = scores.Select(s =>
            {
                BeatmapLeaderboardScore.HighlightType? highlightType = null;

                switch (s.User.Id)
                {
                    case 2:
                        highlightType = BeatmapLeaderboardScore.HighlightType.Own;
                        break;

                    case 1541390:
                        highlightType = BeatmapLeaderboardScore.HighlightType.Friend;
                        break;
                }

                return new PlaylistsLeaderboardScore(s)
                {
                    Rank = s.Position,
                    Highlight = highlightType,
                    TotalItems = totalItems,
                    MaxAttempts = maxAttempts,
                };
            }).ToArray());
        }

        private static APIUserScoreAggregate[] getTestScores(int? maxAttempts = null) =>
        [
            new APIUserScoreAggregate
            {
                Position = 999,
                User = new APIUser
                {
                    Id = 6602580,
                    Username = @"waaiiru",
                    CountryCode = CountryCode.ES,
                    CoverUrl = TestResources.COVER_IMAGE_1,
                },
                Accuracy = 1,
                TotalAttempts = RNG.Next(0, 20),
                CompletedBeatmaps = RNG.Next(5),
                TotalScore = RNG.Next(1_800_000, 8_900_000),
            },
            new APIUserScoreAggregate
            {
                Position = 22333,
                User = new APIUser
                {
                    Id = 1541390,
                    Username = @"Toukai",
                    CountryCode = CountryCode.CA,
                    CoverUrl = TestResources.COVER_IMAGE_2,
                },
                Accuracy = 0.91f,
                TotalAttempts = 2,
                CompletedBeatmaps = 1,
                TotalScore = RNG.Next(50_000, 200_000),
            },
            new APIUserScoreAggregate
            {
                Position = 1,
                User = new APIUser
                {
                    Id = 2,
                    Username = "peppy",
                    CountryCode = CountryCode.AU,
                    CoverUrl = TestResources.COVER_IMAGE_1,
                },
                TotalAttempts = RNG.Next(0, 20),
                Accuracy = 0.89,
                CompletedBeatmaps = 5,
                TotalScore = RNG.Next(10_000_000, 20_000_000),
            },
            new APIUserScoreAggregate
            {
                Position = 110_000,
                User = new APIUser
                {
                    Username = @"No cover",
                    CountryCode = CountryCode.BR,
                },
                Accuracy = 0.75,
                TotalAttempts = RNG.Next(0, 20),
                CompletedBeatmaps = RNG.Next(5),
                TotalScore = RNG.Next(1_800_000, 8_900_000),
            },
            new APIUserScoreAggregate
            {
                Position = 2233,
                User = new APIUser
                {
                    Id = 226597,
                    Username = @"WWWWWWWWWWWWWWWWWWWW",
                    CountryCode = CountryCode.US,
                },
                Accuracy = 0.5,
                TotalAttempts = RNG.Next(0, maxAttempts ?? 1500),
                CompletedBeatmaps = RNG.Next(5),
                TotalScore = RNG.Next(1_800_000, 8_900_000),
            }
        ];
    }
}
