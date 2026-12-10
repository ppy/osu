// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using System.Threading;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Rooms;
using osu.Game.Screens.Select;
using osuTK;

namespace osu.Game.Screens.OnlinePlay.Playlists
{
    public partial class PlaylistsRoomSubScreen
    {
        public partial class PlaylistsLeaderboard : CompositeDrawable
        {
            private readonly Bindable<APIUserScoreAggregate?> userBestScore = new Bindable<APIUserScoreAggregate?>();

            private readonly Room room;

            private FillFlowContainer<PlaylistsLeaderboardScore> scoreFlow = null!;
            private Container userBestContainer = null!;
            private SectionHeader userBestHeader = null!;
            private LoadingLayer loadingLayer = null!;

            private CancellationTokenSource? cancellationTokenSource;

            [Resolved]
            private IAPIProvider api { get; set; } = null!;

            public PlaylistsLeaderboard(Room room)
            {
                this.room = room;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                InternalChild = new GridContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    RowDimensions =
                    [
                        new Dimension(GridSizeMode.AutoSize),
                        new Dimension(),
                        new Dimension(GridSizeMode.AutoSize),
                        new Dimension(GridSizeMode.AutoSize)
                    ],
                    Content = new[]
                    {
                        new Drawable[] { new SectionHeader(OnlinePlayStrings.PlaylistLeaderboard) },
                        new Drawable[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.Both,
                                Children = new Drawable[]
                                {
                                    new OsuScrollContainer
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                        Child = new Container
                                        {
                                            RelativeSizeAxes = Axes.X,
                                            AutoSizeAxes = Axes.Y,
                                            Padding = new MarginPadding { Right = column_padding },
                                            Child = scoreFlow = new FillFlowContainer<PlaylistsLeaderboardScore>
                                            {
                                                RelativeSizeAxes = Axes.X,
                                                AutoSizeAxes = Axes.Y,
                                                Direction = FillDirection.Vertical,
                                                Spacing = new Vector2(5),
                                                Scale = new Vector2(0.8f),
                                                Width = 1 / 0.8f,
                                            }
                                        },
                                    },
                                    loadingLayer = new LoadingLayer
                                    {
                                        RelativeSizeAxes = Axes.Both,
                                    },
                                }
                            }
                        },
                        new Drawable[] { userBestHeader = new SectionHeader(BeatmapLeaderboardWedgeStrings.PersonalBest) { Alpha = 0 } },
                        new Drawable[]
                        {
                            new Container
                            {
                                RelativeSizeAxes = Axes.X,
                                AutoSizeAxes = Axes.Y,
                                Padding = new MarginPadding { Right = column_padding },
                                Child = userBestContainer = new Container
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Scale = new Vector2(0.8f),
                                    Width = 1 / 0.8f,
                                },
                            },
                        }
                    }
                };
            }

            protected override void LoadComplete()
            {
                base.LoadComplete();
                RefetchScores();
            }

            private GetRoomLeaderboardRequest? request;

            public void RefetchScores()
            {
                if (request?.CompletionState == APIRequestCompletionState.Waiting)
                    return;

                request = new GetRoomLeaderboardRequest(room.RoomID!.Value);

                request.Success += res =>
                {
                    userBestScore.Value = res.UserScore;

                    cancellationTokenSource?.Cancel();
                    cancellationTokenSource = null;
                    cancellationTokenSource ??= new CancellationTokenSource();

                    if (res.Leaderboard.Count == 0)
                    {
                        scoreFlow.Clear();
                        loadingLayer.Hide();
                    }
                    else
                    {
                        LoadComponentsAsync(res.Leaderboard.Select((s, index) =>
                        {
                            BeatmapLeaderboardScore.HighlightType? highlightType = null;

                            if (s.UserID == api.LocalUser.Value.Id)
                                highlightType = BeatmapLeaderboardScore.HighlightType.Own;
                            else if (api.LocalUserState.Friends.Any(r => r.TargetID == s.UserID))
                                highlightType = BeatmapLeaderboardScore.HighlightType.Friend;

                            return new PlaylistsLeaderboardScore(s)
                            {
                                Rank = index + 1,
                                Highlight = highlightType,
                                TotalItems = room.Playlist.Count,
                                MaxAttempts = room.MaxAttempts,
                            };
                        }), loaded =>
                        {
                            scoreFlow.Clear();
                            scoreFlow.AddRange(loaded);
                            scoreFlow.FadeIn(400, Easing.OutQuint);
                            loadingLayer.Hide();
                        }, cancellationTokenSource.Token);
                    }

                    userBestContainer.Clear();

                    if (res.UserScore != null)
                    {
                        userBestContainer.Add(new PlaylistsLeaderboardScore(res.UserScore)
                        {
                            Rank = res.UserScore.Position,
                            Highlight = BeatmapLeaderboardScore.HighlightType.Own,
                            TotalItems = room.Playlist.Count,
                            MaxAttempts = room.MaxAttempts,
                        });
                    }

                    userBestHeader.FadeTo(res.UserScore == null ? 0 : 1);
                };

                loadingLayer.Show();
                scoreFlow.FadeTo(0.5f, 400, Easing.OutQuint);
                api.Queue(request);
            }
        }
    }
}
