// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Utils;
using osu.Game.Rulesets.Catch.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Utils;

namespace osu.Game.Rulesets.Catch.Difficulty.Evaluators
{
    public static class MovementEvaluator
    {
        public static double EvaluateDifficultyOf(DifficultyHitObject current, double circleSize)
        {
            var catchCurrent = (CatchDifficultyHitObject)current;
            var catchLast = (CatchDifficultyHitObject?)current.Previous();
            var catchLastLast = (CatchDifficultyHitObject?)current.Previous(1);

            // In catch, clockrate adjustments do not only affect the timings of hitobjects,
            // but also the speed of the player's catcher, which has an impact on difficulty
            double clockRate = current.ClockRate;

            double time_shift = 16 / clockRate;

            double weightedStrainTime = catchCurrent.StrainTime + time_shift;

            double distanceAddition = (DiffUtils.Pow(Math.Abs(catchCurrent.DistanceMoved), 1.3) / 510);
            double sqrtStrain = Math.Sqrt(weightedStrainTime);

            // Direction change bonus.
            if (Math.Abs(catchCurrent.DistanceMoved) > 0.1)
            {
                if (catchLast != null && Math.Abs(catchLast.DistanceMoved) > 0.1 && catchCurrent.MovementDirection != catchLast.MovementDirection)
                {
                    const double direction_change_bonus = 21;
                    const double full_distance_cutoff = 50;

                    double currentDistanceFactor = Math.Min(full_distance_cutoff, Math.Abs(catchCurrent.DistanceMoved)) / full_distance_cutoff;
                    double previousDistanceFactor = Math.Min(full_distance_cutoff, Math.Abs(catchLast.DistanceMoved)) / full_distance_cutoff;

                    distanceAddition += direction_change_bonus / Math.Sqrt(catchLast.StrainTime + time_shift) * currentDistanceFactor * previousDistanceFactor;
                }

                const double base_distance_bonus = 12.5;

                // Base bonus for every movement, giving some weight to streams.
                distanceAddition += base_distance_bonus * Math.Min(Math.Abs(catchCurrent.DistanceMoved), CatchDifficultyHitObject.NORMALIZED_HALF_CATCHER_WIDTH * 2)
                                    / (CatchDifficultyHitObject.NORMALIZED_HALF_CATCHER_WIDTH * 6) / sqrtStrain;
            }

            if (catchLast != null)
                distanceAddition *= calculateRepetitiveSpacingPenalty(catchCurrent, catchLast);

            distanceAddition *= calculateLinearSpacingPenalty(catchCurrent);

            distanceAddition *= calculateEdgeDashBonus(catchCurrent, catchLast, circleSize);

            // There is an edge case where horizontal back and forth sliders create "buzz" patterns which are repeated "movements" with a distance lower than
            // the platter's width but high enough to be considered a movement due to the absolute_player_positioning_error and NORMALIZED_HALF_CATCHER_WIDTH offsets
            // We are detecting this exact scenario. The first back and forth is counted but all subsequent ones are nullified.
            // To achieve that, we need to store the exact distances between consecutive objects.
            if (catchLast != null && catchLastLast != null
                                  && Math.Abs(catchCurrent.Distance) <= CatchDifficultyHitObject.NORMALIZED_HALF_CATCHER_WIDTH * 2
                                  && Precision.AlmostEquals(catchCurrent.Distance, -catchLast.Distance)
                                  && Precision.AlmostEquals(catchLast.Distance, -catchLastLast.Distance)
                                  && Precision.AlmostEquals(catchCurrent.StrainTime, catchLast.StrainTime)
                                  && Precision.AlmostEquals(catchLast.StrainTime, catchLastLast.StrainTime))
                distanceAddition = 0;

            return distanceAddition / weightedStrainTime;
        }

        /// <summary>
        /// Calculates a penalty for the spacing repetitiveness between direction changes.
        /// </summary>
        /// <remarks>
        /// It is harder to catch irregular distances, especially in case of non-hyperdashes which require one to "miss the rhythm on purpose".<br/>
        /// This feature may be treated as a reading penalty: even if the mechanical difficulty is the same, executing it is easier in case of repetitive spacings.<br/>
        /// Penalty is given based on the ratio between the last normalised spacing and the previous normalised spacings.
        /// </remarks>
        private static double calculateRepetitiveSpacingPenalty(CatchDifficultyHitObject current, CatchDifficultyHitObject last)
        {
            double repetitiveSpacingWeight = 0;

            const double repetitive_spacing_cutoff = 0.15;
            const double full_repetitive_spacing_penalty_cutoff = 0.05;
            const double repetitive_timing_cutoff = 0.1;
            const double repetitive_spacing_power = 0.9;

            var currentFlow = current.Flow;
            var lastFlow = last.Flow;

            // Penalty is applied only to the direction changes (under a convention that we exclude DistanceMoved == 0).
            if (!currentFlow.IsFirst(current))
                return 1;

            for (int i = 0; i < Math.Min(lastFlow.Index, 8); i++)
            {
                var prevFlow = lastFlow.Previous(i);

                if (prevFlow == null || prevFlow.DistanceMoved == 0)
                    continue;

                double lastSpacing = Math.Abs(lastFlow.DistanceMoved / lastFlow.StrainTime);
                double prevSpacing = Math.Abs(prevFlow.DistanceMoved / prevFlow.StrainTime);

                double relativeDifference = Math.Abs(lastSpacing / prevSpacing - 1);
                relativeDifference = Math.Max(0, relativeDifference - full_repetitive_spacing_penalty_cutoff); // Handle inaccuracies in repetitive patterns.

                // Scaling by time relative time difference: additional penalty for maintaining the rhythm.
                double relativeTimeDifference = Math.Abs(lastFlow.StrainTime / prevFlow.StrainTime - 1);
                relativeTimeDifference = 5 * Math.Clamp(relativeTimeDifference, 0, repetitive_timing_cutoff); // We apply only 50% of the penalty for different time interval than the current one.

                if (relativeDifference > repetitive_spacing_cutoff)
                    continue;

                repetitiveSpacingWeight += (1 - relativeDifference / repetitive_spacing_cutoff) * (1 - relativeTimeDifference) * DiffUtils.Pow(repetitive_spacing_power, i);
            }

            double repetitiveSpacingBase = current.LastObject.HyperDash ? 0.95 : 0.93;

            return DiffUtils.Pow(repetitiveSpacingBase, repetitiveSpacingWeight);
        }

        /// <summary>
        /// Calculates a penalty for the spacing linearity between current and multiple previous <see cref="CatchDifficultyHitObject"/>s.
        /// </summary>
        /// <remarks>
        /// The penalty reduces the difficulty of streams (series of notes facing the same direction) with consecutive notes preserving the angle.
        /// </remarks>
        private static double calculateLinearSpacingPenalty(CatchDifficultyHitObject current)
        {
            int linearSpacingCount = 0;

            for (int i = 0; i < Math.Min(current.Index, 10); i++)
            {
                var previous = (CatchDifficultyHitObject)current.Previous(i)!;

                // Only same direction movements matter as they do not take any additional inputs.
                if (current.MovementDirection != previous.MovementDirection || current.DistanceMoved == 0 || previous.DistanceMoved == 0)
                    break;

                double currentSpacing = Math.Abs(current.DistanceMoved / current.StrainTime);
                double prevSpacing = Math.Abs(previous.DistanceMoved / previous.StrainTime);

                double relativeDifference = Math.Abs(currentSpacing / prevSpacing - 1);

                if (relativeDifference > 0.05)
                    break;

                linearSpacingCount++;
            }

            return DiffUtils.Pow(0.5, linearSpacingCount);
        }

        private static double calculateEdgeDashBonus(CatchDifficultyHitObject current, CatchDifficultyHitObject? last, double circleSize)
        {
            if (current.LastObject.DistanceToHyperDash > 30f || current.LastObject.HyperDash)
                return 1;

            // Precision value (time window to hit the note) is lower for higher CS assuming the distance to the hyperdash is fixed.
            double edgeDashMultiplier = 2.9 + 0.1 * DiffUtils.Pow(circleSize, 0.8);

            if (last != null && last.LastObject.HyperDash)
                edgeDashMultiplier *= 1.3; // Edge dashes are harder when they appear right after a hyperdash.

            if (last != null && current.MovementDirection == last.MovementDirection)
                edgeDashMultiplier *= 0.75; // Edge dashes in the middle of the streams are easier for both precision and positioning.

            return 1 + edgeDashMultiplier * (30 - current.LastObject.DistanceToHyperDash) / 30;
        }
    }
}
