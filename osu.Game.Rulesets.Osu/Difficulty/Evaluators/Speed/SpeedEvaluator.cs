// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Utils;
using osu.Game.Rulesets.Osu.Difficulty.Preprocessing;

namespace osu.Game.Rulesets.Osu.Difficulty.Evaluators.Speed
{
    public static class SpeedEvaluator
    {
        /// <summary>
        /// Evaluates the difficulty of tapping the current object, based on:
        /// <list type="bullet">
        /// <item><description>time between pressing the previous and current object,</description></item>
        /// <item><description>and how easily they can be cheesed.</description></item>
        /// </list>
        /// </summary>
        public static double EvaluateDifficultyOf(DifficultyHitObject current)
        {
            var osuCurrObj = (OsuDifficultyHitObject)current;
            var osuPrevObj = (OsuDifficultyHitObject?)osuCurrObj.Previous();
            var osuNextObj = (OsuDifficultyHitObject?)osuCurrObj.Next();

            double deltaTime = osuCurrObj.AdjustedDeltaTime;

            if (osuPrevObj != null)
            {
                const double next_delta_influence_on_doubletaps = 0.4;

                // If the current and prev object are a doubletappable double then we want to partially combine their delta times to treat it as a single press
                double doubleTapFeasibility = osuCurrObj.CalculateDoubleTapFeasibility(osuPrevObj, osuNextObj);

                deltaTime += osuPrevObj.AdjustedDeltaTime *
                             doubleTapFeasibility *
                             next_delta_influence_on_doubletaps;
            }

            double speedDifficulty = calculateSpeedBonus(deltaTime);

            return speedDifficulty;
        }

        private static double calculateSpeedBonus(double deltaTime)
        {
            const double min_speed_bonus = 200; // 200 BPM 1/4th
            const double speed_balancing_factor = 44;

            // speedBonus will be 0.0 for BPM < 200
            double speedBonus = 0.0;

            // Add additional scaling bonus for streams/bursts higher than 200bpm
            if (DiffUtils.MillisecondsToBPM(deltaTime) > min_speed_bonus)
                speedBonus = DiffUtils.Pow((DiffUtils.BPMToMilliseconds(min_speed_bonus) - deltaTime) / speed_balancing_factor, 2.1);

            return (1 + speedBonus) * 1000 / deltaTime;
        }
    }
}
