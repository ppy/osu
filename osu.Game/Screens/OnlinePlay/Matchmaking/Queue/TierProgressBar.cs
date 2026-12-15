// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Audio;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Transforms;
using osu.Framework.Layout;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Matchmaking;
using osu.Game.Overlays;
using osu.Game.Scoring;
using osuTK;

namespace osu.Game.Screens.OnlinePlay.Matchmaking.Queue
{
    public partial class TierProgressBar : Container
    {
        public required IReadOnlyList<APIRankedPlayDivision> Divisions { get; init; }

        /// <summary>
        /// The initial state that should be displayed upon load.
        /// </summary>
        /// <remarks>
        /// This can be used when the progress bar needs to start at a certain
        /// rating, for instance on a results screen, when it should animate
        /// from the old rating to the new one after a completed match.
        /// </remarks>
        public MatchmakingUserStats? InitialState
        {
            init
            {
                if (value == null)
                    return;

                currentState.Value = value.Value;
                currentRatingInstantaneous.Value = currentState.Value.Rating;
            }
        }

        private const int displayed_rating_range = 800;

        private readonly Bindable<MatchmakingUserStats> currentState = new Bindable<MatchmakingUserStats>();
        private readonly BindableFloat currentRatingInstantaneous = new BindableFloat();

        // Should we assume that ratings in the provided list of divisions
        // are always continuous? The list is coming from a trusted source
        // (web or hardcoded), so it's probably not worth it to explicitly
        // validate.
        private int lowerBound => Divisions[0].StartRating;
        private int upperBound => Divisions[^1].EndRating;

        /// <summary>
        /// The width currently being taken up by a single rating point.
        /// </summary>
        private float widthPerRating;

        private readonly Box background;
        private readonly Container segmentWindow;
        private readonly FillFlowContainer<Segment> segmentFlow;
        private readonly RatingToNextDivisionDisplay nextDivDisplay;

        private readonly LayoutValue layout = new LayoutValue(Invalidation.DrawSize);

        /// <summary>
        /// Whether to play samples and additional fla
        /// </summary>
        public readonly Bindable<bool> WithFlair = new Bindable<bool>(true);

        public TierProgressBar()
        {
            // Set fixed height so that we don't get any extraneous layout invalidations
            // due to the `nextDivDisplay` fade in/out triggering autosizing;
            Height = 56;

            Children = new Drawable[]
            {
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 50,
                    Masking = true,
                    CornerRadius = 15,
                    EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Offset = new Vector2(0, 3),
                        Radius = 3,
                        Colour = Colour4.Black.Opacity(0.25f),
                    },
                    Child = background = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                    },
                },
                segmentWindow = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Masking = true,
                    Children = new Drawable[]
                    {
                        segmentFlow = new FillFlowContainer<Segment>
                        {
                            AutoSizeAxes = Axes.Both,
                            Padding = new MarginPadding { Top = 10 },
                            Direction = FillDirection.Horizontal,
                        },
                    },
                },
                nextDivDisplay = new RatingToNextDivisionDisplay
                {
                    CurrentState = { BindTarget = currentState },
                    Anchor = Anchor.TopCentre,
                    Alpha = 0,
                },
            };

            AddLayout(layout);
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colourProvider, AudioManager audio)
        {
            background.Colour = colourProvider.Background5;

            createDivisionSegments();
            updateDivisionSegmentSizes();

            AddInternal(tickSample = new DrawableSample(audio.Samples.Get(@"Multiplayer/Matchmaking/Ranked/rank-tier-xp")));
            tickSample.Frequency.BindTo(tickPlaybackPitch);

            currentRatingInstantaneous.ValueChanged += playRatingChangeAudioFeedback;
        }

        protected override void Update()
        {
            base.Update();

            if (!layout.IsValid)
            {
                // Cancel animations if screen has been resized.
                // Positioning of `segmentFlow` inside `segmentWindow` is dependent on
                // the `DrawWidth` of the latter at the moment the transform begins,
                // so we can no longer rely on it after a resize.
                FinishTransforms(true);

                updateDivisionSegmentSizes();
                layout.Validate();
            }
        }

        private void createDivisionSegments()
        {
            // Clamp displayed rating to division bounds so that the component
            // doesn't display an invalid state if an initial state isn't provided.
            int ratingClamped = Math.Clamp(currentState.Value.Rating, lowerBound, upperBound);

            currentState.Value = currentState.Value with { Rating = ratingClamped };
            currentRatingInstantaneous.Value = ratingClamped;

            segmentFlow.Clear();

            // Insert a blank/grayed out segment starting at 0 rating and ending
            // at the beginning of the first real division. This is done so that
            // there is no empty space on the left side of the drawable for low
            // ratings.
            segmentFlow.Add(new Segment(lowerBound - 1));

            segmentFlow.AddRange(Divisions.Select(d => new DivisionSegment(d)
            {
                WithFlair = { BindTarget = WithFlair },
                CurrentRating = { BindTarget = currentRatingInstantaneous },
            }));

            // Similarly, insert a blank segment at the end of the progress bar
            // to fill the empty space that would otherwise be shown at high ratings.
            segmentFlow.Add(new Segment(displayed_rating_range));
        }

        private const int rating_change_duration = 1600;
        private static readonly IEasingFunction rating_change_easing = new CubicBezierEasingFunction(0, 0, 0, 1);

        private static readonly IEasingFunction flow_easing = new CubicBezierEasingFunction(0.15, 0.6, 0, 1);
        private static readonly IEasingFunction flow_easing_small_change = new CubicBezierEasingFunction(0, 0, 0, 1);

        private static readonly IEasingFunction next_div_display_fade = new CubicBezierEasingFunction(0.5, 0, 0.5, 1);

        public void UpdateState(MatchmakingUserStats newState) // TODO: why isn't this a bindable?
        {
            if (newState.Rating < lowerBound || newState.Rating > upperBound)
                throw new ArgumentException("Rating is outside the division bounds.");

            if (currentState.Value == newState)
                return;

            // Use a different, less 'jerky' easing function for small rating changes.
            IEasingFunction flowEasing = Math.Abs(currentState.Value.Rating - newState.Rating) <= 300
                ? flow_easing_small_change
                : flow_easing;

            playChangeSample(newState.Rating - currentState.Value.Rating);

            currentState.Value = newState;

            this.TransformBindableTo(currentRatingInstantaneous, currentState.Value.Rating, rating_change_duration, rating_change_easing);
            segmentFlow.MoveToX(calculateContainerOffset(currentState.Value.Rating), rating_change_duration, flowEasing);

            var nextDivDisplayTransform = nextDivDisplay.FadeOut(100, next_div_display_fade);

            if (currentState.Value.Rating >= Divisions.First(d => d.Tier == RankingTier.Lustrous).StartRating)
                return;

            nextDivDisplayTransform
                .Then()
                .Schedule(() => nextDivDisplay.UpdateLabel())
                .Delay(1000)
                .FadeIn(200, next_div_display_fade);
        }

        private void updateDivisionSegmentSizes()
        {
            // We want the amount of displayed divisions/segments to remain consistent
            // regardless of screen dimensions.
            widthPerRating = segmentWindow.DrawWidth / displayed_rating_range;
            segmentFlow.X = calculateContainerOffset(currentState.Value.Rating);

            foreach (var segment in segmentFlow)
                segment.Width = segment.RatingWidth * widthPerRating;
        }

        /// <summary>
        /// Calculates the value that <see cref="segmentFlow"/> should be offset by in the
        /// X axis so that the specified rating will be centered in <see cref="segmentWindow"/>.
        /// </summary>
        private float calculateContainerOffset(float rating)
        {
            // Since the valid rating range starts from a number higher than 0, this calculation
            // depends on `segmentFlow` to have some drawables in it which occupy the width that
            // would normally be taken up by the unused `0` to `lowerBound` rating range.
            //
            // This is currently done by inserting a blank segment at the beginning of `segmentFlow`
            // in the `Divisions` setter.
            float filledBarLength = rating * widthPerRating;
            return -filledBarLength + segmentWindow.DrawWidth / 2;
        }

        #region sound design

        private double sampleLastPlaybackTime;
        private float lastTickValue;
        private readonly Bindable<double> tickPlaybackPitch = new Bindable<double>();
        private DrawableSample? tickSample;

        private void playRatingChangeAudioFeedback(ValueChangedEvent<float> obj)
        {
            if (!WithFlair.Value || Time.Current - sampleLastPlaybackTime <= 30)
                return;

            if (Math.Abs(obj.NewValue - lastTickValue) < 1)
                return;

            tickSample?.Play();

            sampleLastPlaybackTime = Time.Current;
            lastTickValue = obj.NewValue;
        }

        private void playChangeSample(int change)
        {
            if (!WithFlair.Value)
                return;

            int distance = Math.Abs(change);
            double pitchChangeAmount = Math.Min(1, (double)distance / displayed_rating_range);
            double targetPitch = Math.Clamp(change > 0 ? 1 + pitchChangeAmount : 1 - pitchChangeAmount, 0.7f, 3f);

            tickPlaybackPitch.Value = 1;
            this.TransformBindableTo(tickPlaybackPitch, targetPitch, rating_change_duration, rating_change_easing);
        }

        #endregion
    }
}
