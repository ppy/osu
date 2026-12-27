// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Audio.Sample;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Sprites;
using osu.Game.Graphics;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Extended;
using osuTK;

namespace osu.Game.Screens.RankingV2.Catalogue
{
    public partial class RateBeatmapPanel : StatisticItemPanel
    {
        private RatingToggleButton likeButton = null!;
        private RatingToggleButton dislikeButton = null!;
        private RatingToggleButton favouriteButton = null!;

        private LoadingLayer loadingLayer = null!;

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private IAPIProvider api { get; set; } = null!;

        public RateBeatmapPanel()
            : base(ResultsScreenStrings.RateBeatmapPanelHeader)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Children =
            [
                new FillFlowContainer
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                    Direction = FillDirection.Horizontal,
                    Padding = new MarginPadding { Horizontal = 15, },
                    Spacing = new Vector2(5),
                    Children =
                    [
                        likeButton = new RatingToggleButton
                        {
                            Text = ResultsScreenStrings.RateBeatmapPanelLike,
                            Icon = FontAwesome.Solid.ThumbsUp,
                            ActiveLighterColour = colours.Lime1,
                            ActiveDarkerColour = colours.Lime3,
                            Width = 120,
                            Height = 40,
                            Action = () => submitRating(likeButton.Active.Value ? null : 10),
                        },
                        dislikeButton = new RatingToggleButton
                        {
                            Text = ResultsScreenStrings.RateBeatmapPanelDislike,
                            Icon = FontAwesome.Solid.ThumbsDown,
                            ActiveLighterColour = colours.Orange1,
                            ActiveDarkerColour = colours.Orange3,
                            Width = 120,
                            Height = 40,
                            Action = () => submitRating(dislikeButton.Active.Value ? null : 1),
                        },
                    ]
                },
                favouriteButton = new RatingToggleButton
                {
                    Anchor = Anchor.CentreRight,
                    Origin = Anchor.CentreRight,
                    Text = ResultsScreenStrings.RateBeatmapPanelFavourite,
                    ActiveLighterColour = colours.Pink0,
                    ActiveDarkerColour = colours.Pink2,
                    Margin = new MarginPadding { Right = 15 },
                    Width = 140,
                    Height = 40,
                    Action = toggleFavourite,
                },
            ];

            AddInternal(loadingLayer = new LoadingLayer(dimBackground: true, withBox: false));
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            score.BindValueChanged(_ => scoreChanged(), true);
            favouriteButton.Active.BindValueChanged(_ =>
            {
                favouriteButton.Icon = favouriteButton.Active.Value ? FontAwesome.Solid.Heart : FontAwesome.Regular.Heart;
            }, true);
        }

        private void scoreChanged()
        {
            likeButton.Active.Disabled = dislikeButton.Active.Disabled = favouriteButton.Active.Disabled = false;

            int? beatmapSetId = score.Value.Beatmap?.BeatmapSet?.OnlineID;

            if (beatmapSetId > 0)
            {
                loadingLayer.Show();

                favouriteButton.Active.Value = api.LocalUserState.FavouriteBeatmapSets.Contains(beatmapSetId.Value);

                // TODO: probably also check if user has local scores that indicate they can rate
                // (similar treatment as tagging the beatmap)

                var req = new GetBeatmapSetRatingRequest(beatmapSetId.Value);
                req.Success += response =>
                {
                    if (!string.IsNullOrEmpty(response.DisallowRatingReason))
                    {
                        // Temporarily remove any disabled flag to avoid exception.
                        likeButton.Active.Disabled = dislikeButton.Active.Disabled = false;
                        likeButton.Active.Value = dislikeButton.Active.Value = false;
                        likeButton.Active.Disabled = dislikeButton.Active.Disabled = true;
                        likeButton.TooltipText = dislikeButton.TooltipText = response.DisallowRatingReason;
                    }
                    else
                    {
                        showRating(response.UserRating);
                    }

                    loadingLayer.Hide();
                };
                api.Queue(req);
            }
            else
            {
                likeButton.Active.Value = dislikeButton.Active.Value = favouriteButton.Active.Value = false;
                likeButton.Active.Disabled = dislikeButton.Active.Disabled = favouriteButton.Active.Disabled = true;
                likeButton.TooltipText = dislikeButton.TooltipText = favouriteButton.TooltipText = ResultsScreenStrings.RateBeatmapPanelCannotRateOffline;
            }
        }

        private void toggleFavourite()
        {
            int? setId = score.Value.Beatmap?.BeatmapSet?.OnlineID;
            Debug.Assert(setId > 0);

            bool requestedFavouriteState = !favouriteButton.Active.Value;

            loadingLayer.Show();

            var request = new PostBeatmapFavouriteRequest(setId.Value, requestedFavouriteState ? BeatmapFavouriteAction.Favourite : BeatmapFavouriteAction.UnFavourite);
            request.Success += () =>
            {
                favouriteButton.Active.Value = requestedFavouriteState;
                api.LocalUserState.UpdateFavouriteBeatmapSets();
                loadingLayer.Hide();
            };
            api.Queue(request);
        }

        private void submitRating(int? rating)
        {
            int? setId = score.Value.Beatmap?.BeatmapSet?.OnlineID;
            Debug.Assert(setId > 0);

            loadingLayer.Show();

            var request = new RateBeatmapSetRequest(setId.Value, rating);
            request.Success += () =>
            {
                showRating(rating);
                loadingLayer.Hide();
            };
            api.Queue(request);
        }

        private void showRating(int? rating)
        {
            dislikeButton.Active.Value = rating <= 5;
            likeButton.Active.Value = rating > 5;
        }

        public partial class RatingToggleButton : ShearedButtonWithIcon
        {
            private Sample? sampleOff;
            private Sample? sampleOn;

            /// <summary>
            /// Whether this button is currently toggled to an active state.
            /// </summary>
            public BindableBool Active { get; } = new BindableBool();

            public new Action? Action { get; init; }

            [BackgroundDependencyLoader]
            private void load(AudioManager audio)
            {
                sampleOn = audio.Samples.Get(@"UI/check-on");
                sampleOff = audio.Samples.Get(@"UI/check-off");
            }

            public required Colour4 ActiveDarkerColour { get; init; }
            public required Colour4 ActiveLighterColour { get; init; }

            protected override HoverSounds CreateHoverSounds(HoverSampleSet sampleSet) => new HoverSounds(sampleSet);

            protected override void LoadComplete()
            {
                Active.BindDisabledChanged(disabled => base.Action = disabled ? null : Action, true);
                Active.BindValueChanged(_ =>
                {
                    UpdateActiveState();
                    playSample();
                });

                UpdateActiveState();
                base.LoadComplete();
            }

            protected virtual void UpdateActiveState()
            {
                DarkerColour = Active.Value ? ActiveDarkerColour : ColourProvider.Background3;
                LighterColour = Active.Value ? ActiveLighterColour : ColourProvider.Background1;
                TextColour = Active.Value ? ColourProvider.Background6 : ColourProvider.Content1;
            }

            private void playSample()
            {
                if (Active.Value)
                    sampleOn?.Play();
                else
                    sampleOff?.Play();
            }
        }
    }
}
