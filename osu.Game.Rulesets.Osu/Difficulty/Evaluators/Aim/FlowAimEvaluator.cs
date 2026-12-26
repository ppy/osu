// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Difficulty.Preprocessing;
using osu.Game.Rulesets.Osu.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Objects;
using osuTK;

namespace osu.Game.Rulesets.Osu.Difficulty.Evaluators.Aim
{
    public static class FlowAimEvaluator
    {
        /// <summary>
        /// Evaluates difficulty of "flow aim" - aiming pattern where player doesn't stop their cursor on every object and instead "flows" through them.
        /// </summary>
        public static double EvaluateDifficultyOf(DifficultyHitObject current, bool withSliderTravelDistance)
        {
            var osuNextObj = (OsuDifficultyHitObject?)current.Next();
            var osuCurrObj = (OsuDifficultyHitObject)current;
            var osuLastObj = (OsuDifficultyHitObject?)current.Previous();
            var osuLastLastObj = (OsuDifficultyHitObject?)current.Previous(1);

            if (current.BaseObject is Spinner || osuLastObj == null || osuLastLastObj == null)
                return 0;

            double currDistance = withSliderTravelDistance ? osuCurrObj.LazyJumpDistance : osuCurrObj.JumpDistance;
            double prevDistance = withSliderTravelDistance ? osuLastObj.LazyJumpDistance : osuLastObj.JumpDistance;

            double currVelocity = calculateVelocity(
                osuCurrObj,
                osuLastObj,
                currDistance,
                withSliderTravelDistance);

            double prevVelocity = prevDistance / osuLastObj.AdjustedDeltaTime;

            double flowDifficulty = currVelocity;

            flowDifficulty *= calculateRhythmChangeBonus(osuCurrObj, osuLastObj);
            flowDifficulty *= calculateAngularVelocityBonus(osuCurrObj, osuLastObj);

            flowDifficulty += calculateAcuteAngleBonus(
                osuCurrObj,
                osuLastObj,
                osuLastLastObj,
                osuNextObj,
                currVelocity,
                prevVelocity,
                withSliderTravelDistance);

            flowDifficulty += calculateVelocityChangeBonus(
                osuCurrObj,
                osuLastObj,
                currVelocity,
                prevVelocity,
                currDistance,
                calculateOverlapWeight(osuCurrObj, osuLastObj, osuLastLastObj),
                withSliderTravelDistance);

            if (osuCurrObj.BaseObject is Slider slider && withSliderTravelDistance)
            {
                flowDifficulty += calculateSliderBonus(osuCurrObj, slider);
            }

            // Final velocity is being raised to a power because flow difficulty scales harder with both high distance and time, and we want to account for that
            flowDifficulty = DiffUtils.Pow(flowDifficulty, 1.32);

            flowDifficulty += osuCurrObj.SmallCircleBonus * 0.9;

            // Reduce difficulty for low spacing since spacing below radius is always to be flowed
            return flowDifficulty * DiffUtils.Smootherstep(currDistance, 0, OsuDifficultyHitObject.NORMALISED_RADIUS);
        }

        private static double calculateRhythmChangeBonus(OsuDifficultyHitObject current, OsuDifficultyHitObject last)
        {
            const double maximum_rhythm_change_bonus = 0.1;

            double bonus = DiffUtils.Pow(
                (Math.Max(current.AdjustedDeltaTime, last.AdjustedDeltaTime) - Math.Min(current.AdjustedDeltaTime, last.AdjustedDeltaTime)) / 50,
                4);

            return 1 + Math.Min(maximum_rhythm_change_bonus, bonus);
        }

        /// <summary>
        /// Scales flow difficulty by angular velocity.
        /// This nerfs consistent angles whilst buffing "erratic" flow.
        /// </summary>
        private static double calculateAngularVelocityBonus(OsuDifficultyHitObject current, OsuDifficultyHitObject last)
        {
            if (current.Angle == null || last.Angle == null)
                return 1;

            double angleDifference = Math.Abs(current.Angle.Value - last.Angle.Value);
            double angleDifferenceAdjusted = Math.Sin(angleDifference / 2) * 180.0;
            double angularVelocity = angleDifferenceAdjusted / (current.AdjustedDeltaTime * 0.1);

            return 0.75 + 0.3 * Math.Log10(1 + angularVelocity / 2.0);
        }

        private static double calculateAcuteAngleBonus(
            OsuDifficultyHitObject current,
            OsuDifficultyHitObject last,
            OsuDifficultyHitObject lastLast,
            OsuDifficultyHitObject? next,
            double currVelocity,
            double prevVelocity,
            bool withSliderTravelDistance)
        {
            const double acute_angle_multiplier = 0.75;

            if (current.Angle == null || next?.Angle == null)
                return 0;

            double nextDistance = withSliderTravelDistance ? next.LazyJumpDistance : next.JumpDistance;
            double nextVelocity = calculateVelocity(next, current, nextDistance, withSliderTravelDistance);

            double currAcuteness = AngleUtils.CalculateAcuteness(current.Angle.Value);
            double nextAcuteness = AngleUtils.CalculateAcuteness(next.Angle.Value);

            double acuteness;
            double overlapWeight;
            double velocity;

            // We want to evaluate flow turns at the center point of the actual turn, but curr.Angle is a prev2-prev-curr angle.
            // The issue with changing that to prev-curr-next is that we might evaluate the second note of a flow pattern as snap if prev is acute.
            // With min(curr,next) the evaluation (assuming acute affects snap/flow probability enough) behaves roughly like this:
            //
            //    flow (prev-curr-next and prev2-prev-curr evaluates as wide)
            //     🡓🡓
            //     ooo 🡐 flow (prev2-prev-curr evaluates as wide)
            //      /
            //   ooo 🡐 snap (prev2-prev-curr evaluates as acute)
            //   🡑🡑
            //  flow (prev-curr-next evaluates as wide)
            //
            //
            //  flow (prev-curr-next and prev2-prev-curr evaluates as wide)
            //   🡓🡓
            //   ooo 🡐 flow (prev-curr-next and prev2-prev-curr evaluates as wide)
            //      \
            //     ooo 🡐 snap (prev-curr-next evaluates as acute as the center point of the turn)
            //     🡑🡑
            //    flow (prev-curr-next evaluates as wide)
            //
            // In both examples the first object in a flow pattern is evaluated as acute (likely snap) and the rest are wide (likely flow).
            if (currAcuteness < nextAcuteness)
            {
                acuteness = currAcuteness;
                overlapWeight = calculateOverlapWeight(current, last, lastLast);
                velocity = Math.Min(prevVelocity, currVelocity);
            }
            else
            {
                acuteness = nextAcuteness;
                overlapWeight = calculateOverlapWeight(next, current, last);
                velocity = Math.Min(nextVelocity, currVelocity);
            }

            return velocity * acuteness * overlapWeight * acute_angle_multiplier;
        }

        private static double calculateVelocityChangeBonus(
            OsuDifficultyHitObject current,
            OsuDifficultyHitObject previous,
            double currVelocity,
            double prevVelocity,
            double currDistance,
            double overlappedNotesWeight,
            bool withSliderTravelDistance)
        {
            const double velocity_change_multiplier = 2.0;

            if (Math.Max(prevVelocity, currVelocity) == 0)
                return 0;

            if (withSliderTravelDistance)
                currVelocity = currDistance / current.AdjustedDeltaTime;

            const double velocity_distance_cap = OsuDifficultyHitObject.NORMALISED_DIAMETER * 1.1;

            currVelocity = Math.Min(currVelocity, velocity_distance_cap / current.AdjustedDeltaTime);
            prevVelocity = Math.Min(prevVelocity, velocity_distance_cap / previous.AdjustedDeltaTime);

            // Scale with ratio of difference compared to 0.5 * max dist.
            double distRatio = DiffUtils.Smoothstep(Math.Abs(prevVelocity - currVelocity) / Math.Max(prevVelocity, currVelocity), 0, 1);

            double velocityChangeBonus = Math.Abs(prevVelocity - currVelocity) * distRatio;

            velocityChangeBonus *= DiffUtils.Pow(Math.Min(current.AdjustedDeltaTime, previous.AdjustedDeltaTime) / Math.Max(current.AdjustedDeltaTime, previous.AdjustedDeltaTime), 3);

            return velocityChangeBonus *
                   overlappedNotesWeight *
                   velocity_change_multiplier;
        }

        private static double calculateSliderBonus(OsuDifficultyHitObject current, Slider slider)
        {
            const double slider_multiplier = 1.0;

            // Bonus for repeat sliders until a better per nested object strain system can be achieved.
            double adjustedTravelDistance = current.LazyTravelDistance * Math.Max(1, DiffUtils.Pow(slider.RepeatCount, 0.3));

            // Reward sliders based on velocity.
            double sliderBonus = adjustedTravelDistance / current.LazyTravelTime;

            return sliderBonus * slider_multiplier;
        }

        private static double calculateVelocity(OsuDifficultyHitObject current, OsuDifficultyHitObject previous, double currDistance, bool withSliderTravelDistance)
        {
            double currVelocity = currDistance / current.AdjustedDeltaTime;

            // If the last object is a slider, then we extend the travel velocity through the slider into the current object.
            if (previous.BaseObject is Slider && withSliderTravelDistance)
            {
                double sliderDistance = previous.LazyTravelDistance + current.LazyJumpDistance;
                currVelocity = Math.Max(currVelocity, sliderDistance / current.AdjustedDeltaTime);
            }

            return currVelocity;
        }

        private static double calculateOverlapWeight(OsuDifficultyHitObject current, OsuDifficultyHitObject previous, OsuDifficultyHitObject lastLast)
        {
            double o1 = calculateOverlapFactor(current, previous);
            double o2 = calculateOverlapFactor(current, lastLast);
            double o3 = calculateOverlapFactor(previous, lastLast);

            return 1 - DiffUtils.Pow((o1 + o2 + o3) / 3, 2);
        }

        private static double calculateOverlapFactor(OsuDifficultyHitObject first, OsuDifficultyHitObject second)
        {
            var firstBase = (OsuHitObject)first.BaseObject;
            var secondBase = (OsuHitObject)second.BaseObject;
            double objectRadius = firstBase.Radius;

            double distance = Vector2.Distance(firstBase.StackedPosition, secondBase.StackedPosition);
            return Math.Clamp(1 - DiffUtils.Pow(Math.Max(distance - objectRadius, 0) / objectRadius, 2), 0, 1);
        }
    }
}
