// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Utils;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu.Difficulty.Preprocessing;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Osu.Objects;

namespace osu.Game.Rulesets.Osu.Difficulty.Evaluators
{
    public static class FlashlightEvaluator
    {
        /// <summary>
        /// Evaluates the difficulty of memorising and hitting an object, based on:
        /// <list type="bullet">
        /// <item><description>distance between a number of previous objects and the current object,</description></item>
        /// <item><description>the visual opacity of the current object,</description></item>
        /// <item><description>the angle made by the current object,</description></item>
        /// <item><description>length and speed of the current object (for sliders),</description></item>
        /// <item><description>and whether the hidden mod is enabled.</description></item>
        /// </list>
        /// </summary>
        public static double EvaluateDifficultyOf(DifficultyHitObject current, IReadOnlyList<Mod> mods)
        {
            if (current.BaseObject is Spinner)
                return 0;

            const double flashlight_radius_before_scaling = 120.0; // The distance objects can be _easily_ seen.

            const double max_opacity_bonus = 0.4;
            const double hidden_bonus = 1.2;

            var osuCurrent = (OsuDifficultyHitObject)current;
            var osuHitObject = (OsuHitObject)osuCurrent.BaseObject;

            double scalingFactor = 52.0 / osuHitObject.Radius;
            double smallDistNerf = 1.0;
            double cumulativeStrainTime = 0.0;

            double flashlightDifficulty = 0.0;
            double angleRepeatCount = 0.0;

            bool hiddenWithoutSettings = mods.OfType<OsuModHidden>().Any(m => m.UsesDefaultConfiguration);

            OsuDifficultyHitObject lastObj = osuCurrent;

            var flashlight = mods.OfType<OsuModFlashlight>().First();

            double flashlightRadius = flashlight_radius_before_scaling * flashlight.SizeMultiplier.Value;
            if (flashlight.ComboBasedSize.Value)
                flashlightRadius *= getComboScaleFor(current.Index + 1); // Index doesn't equal combo, but it's a worthy simplification.

            // This is iterating backwards in time from the current object.
            for (int i = 0; i < Math.Min(current.Index, 10); i++)
            {
                var currentObj = (OsuDifficultyHitObject)current.Previous(i)!;
                var currentHitObject = (OsuHitObject)currentObj.BaseObject;

                cumulativeStrainTime += lastObj.AdjustedDeltaTime;

                double jumpDistance = (osuHitObject.StackedPosition - currentHitObject.StackedEndPosition).Length;

                // We want to nerf objects that can be easily seen within the Flashlight circle radius.
                if (i == 0)
                    smallDistNerf = Math.Min(1.0, jumpDistance / flashlightRadius);

                // We also want to nerf stacks so that only the first object of the stack is accounted for.
                double stackNerf = Math.Min(1.0, (currentObj.LazyJumpDistance / scalingFactor) / 25.0);

                // Bonus based on how visible the object is.
                double opacityBonus = 1.0 + max_opacity_bonus * (1.0 - osuCurrent.OpacityAt(currentHitObject.StartTime, hiddenWithoutSettings));

                flashlightDifficulty += stackNerf * opacityBonus * scalingFactor * jumpDistance / cumulativeStrainTime;

                if (currentObj.Angle != null && osuCurrent.Angle != null)
                {
                    double angleDifference = Math.Abs(currentObj.Angle.Value - osuCurrent.Angle.Value);

                    angleRepeatCount += DiffUtils.ReverseLerp(angleDifference, double.DegreesToRadians(2), 0) *
                                        Math.Max(1.0 - 0.1 * i, 0.0); // Objects further back in time should count less for the nerf.
                }

                lastObj = currentObj;
            }

            flashlightDifficulty = DiffUtils.Pow(smallDistNerf * flashlightDifficulty, 2);

            flashlightDifficulty *= calculateRepeatedAngleNerf(angleRepeatCount);

            if (mods.OfType<OsuModHidden>().Any())
                flashlightDifficulty *= hidden_bonus; // Additional bonus for Hidden due to there being no approach circles.

            if (osuCurrent.BaseObject is Slider slider)
                flashlightDifficulty += calculateSliderBonus(osuCurrent, slider, scalingFactor, flashlightRadius);

            return flashlightDifficulty;
        }

        private static double calculateRepeatedAngleNerf(double angleRepeatCount)
        {
            const double min_angle_multiplier = 0.2;

            // Nerf patterns with repeated angles.
            return min_angle_multiplier + (1.0 - min_angle_multiplier) / (angleRepeatCount + 1.0);
        }

        private static double calculateSliderBonus(OsuDifficultyHitObject osuCurrent, Slider slider, double scalingFactor, double flashlightRadius)
        {
            const double slider_multiplier = 2.5;
            const double repeat_nerf = 0.1;

            // Invert the scaling factor to determine the true travel distance independent of circle size.
            double pixelTravelDistance = osuCurrent.LazyTravelDistance / scalingFactor / (slider.RepeatCount + 1);

            // Longer and faster sliders require more memorisation.
            double sliderBonus = DiffUtils.Pow(osuCurrent.LazyTravelDistance, 0.8) *
                                 DiffUtils.Logistic(slider.Velocity * osuCurrent.ClockRate, 1.2, 10.0);

                // Nerf sliders whose movement is easily seen from the Flashlight radius and slider follow circle.
                sliderBonus *= Math.Min(1.0, pixelTravelDistance / (flashlightRadius + 75.0));

            // Nerf sliders whose lazy distance is much shorter than the path distance.
            if (slider.Path.Distance > 0)
                sliderBonus *= Math.Min(1.0, 2.0 * pixelTravelDistance / slider.Path.Distance);

            // Nerf sliders with repeats, as less memorisation is required.
            if (slider.RepeatCount > 0)
                sliderBonus /= repeat_nerf * slider.RepeatCount + 1;

            return sliderBonus * slider_multiplier;
        }

        // https://github.com/ppy/osu/blob/efe47bc175ab83401905c61d69c374961d08d21c/osu.Game/Rulesets/Mods/ModFlashlight.cs#L190
        private static float getComboScaleFor(int combo)
        {
            if (combo >= 200)
                return 0.625f; // = 2.0 / 3.2
            if (combo >= 100)
                return 0.8125f; // = 2.6 / 3.2

            return 1.0f;
        }
    }
}
