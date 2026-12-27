// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Game.Rulesets.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Difficulty.Preprocessing;
using osu.Game.Rulesets.Osu.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Objects;

namespace osu.Game.Rulesets.Osu.Difficulty.Evaluators.Aim
{
    public static class AgilityEvaluator
    {
        /// <summary>
        /// Evaluates the difficulty of fast aiming
        /// </summary>
        public static double EvaluateDifficultyOf(OsuDifficultyHitObject current)
        {
            const double previous_delta_influence = 0.5;

            if (current.BaseObject is Spinner)
                return 0;

            var previous = (OsuDifficultyHitObject?)current.Previous();

            // Assume that the player always uses at least the full great hitwindow for the movement
            double currentDelta = Math.Max(current.AdjustedDeltaTime, current.HitWindowGreat);

            // For objects that are stacked we want to reduce the agility difficulty slightly by combining delta times of both objects together
            // Because we can assume that they likely would be done in one movement.
            double previousDelta = 0;

            if (previous != null)
            {
                previousDelta = previous.AdjustedDeltaTime *
                                DiffUtils.ReverseLerp(previous.LazyJumpDistance, OsuDifficultyHitObject.NORMALISED_RADIUS, 0);
            }

            double combinedDelta = currentDelta + previousDelta * previous_delta_influence;

            double angleSwitchingBonus = calculateAngleSwitchingBonus(current, previous);

            double agilityDifficulty = (1 + angleSwitchingBonus) * 20_000_000 / DiffUtils.Pow(combinedDelta, 3.3);

            agilityDifficulty += current.SmallCircleBonus * 5.0;

            return agilityDifficulty;
        }

        private static double calculateAngleSwitchingBonus(OsuDifficultyHitObject current, OsuDifficultyHitObject? previous)
        {
            const double angle_switching_bonus = 0.8;

            if (current.Angle == null || previous?.Angle == null)
                return 0;

            double acutenessDifference = 1 - Math.Min(AngleUtils.CalculateAcuteness(current.Angle.Value), DiffUtils.Pow(AngleUtils.CalculateAcuteness(previous.Angle.Value), 3));

            double rhythmDifferencePenalty = DiffUtils.Pow(Math.Min(current.AdjustedDeltaTime, previous.AdjustedDeltaTime) / Math.Max(current.AdjustedDeltaTime, previous.AdjustedDeltaTime),
                3);

            return acutenessDifference *
                   rhythmDifferencePenalty *
                   DiffUtils.ReverseLerp(previous.LazyJumpDistance, OsuDifficultyHitObject.NORMALISED_RADIUS, OsuDifficultyHitObject.NORMALISED_DIAMETER) *
                   angle_switching_bonus;
        }
    }
}
