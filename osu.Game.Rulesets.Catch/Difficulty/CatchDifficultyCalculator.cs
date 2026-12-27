// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps;
using osu.Game.Rulesets.Catch.Beatmaps;
using osu.Game.Rulesets.Catch.Difficulty.Preprocessing;
using osu.Game.Rulesets.Catch.Difficulty.Skills;
using osu.Game.Rulesets.Catch.Mods;
using osu.Game.Rulesets.Catch.Objects;
using osu.Game.Rulesets.Catch.UI;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Mods;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Catch.Difficulty
{
    public class CatchDifficultyCalculator : DifficultyCalculator
    {
        private const double difficulty_multiplier = 5.94;

        private double clockRate;

        public override int Version => 20260706;

        public CatchDifficultyCalculator(IRulesetInfo ruleset, IWorkingBeatmap beatmap)
            : base(ruleset, beatmap)
        {
        }

        protected override DifficultyAttributes CreateDifficultyAttributes(IBeatmap beatmap, Mod[] mods, Skill[] skills)
        {
            if (beatmap.HitObjects.Count == 0)
                return new CatchDifficultyAttributes { Mods = mods };

            var movement = skills.OfType<Movement>().Single();
            double movementRating = Math.Sqrt(movement.DifficultyValue()) * difficulty_multiplier;

            double visibilityBonus = calculateVisibilityBonus(beatmap, mods);
            double starRating = movementRating * visibilityBonus;

            CatchDifficultyAttributes attributes = new CatchDifficultyAttributes
            {
                StarRating = starRating,
                Mods = mods,
                MaxCombo = beatmap.GetMaxCombo(),
            };

            return attributes;
        }

        /// <summary>
        /// Calculates the bonus for beatmap stats like approach rate and visibility-affecting mods like HD and FL.
        /// </summary>
        private double calculateVisibilityBonus(IBeatmap beatmap, Mod[] mods)
        {
            double visibilityBonus = 1.0;
            double approachRate = calculateRateAdjustedApproachRate(beatmap.Difficulty.ApproachRate, clockRate);

            double approachRateFactor = 1.0;
            if (approachRate > 9.0)
                approachRateFactor += 0.045 * (approachRate - 9.0); // 4.5% for each AR above 9
            if (approachRate > 10.0)
                approachRateFactor += 0.045 * (approachRate - 10.0); // Additional 4.5% at AR 11, 13.5% total
            else if (approachRate < 8.0)
                approachRateFactor += 0.01 * (8.0 - approachRate); // 1% for each AR below 8

            visibilityBonus *= approachRateFactor;

            if (mods.Any(m => m is ModHidden))
            {
                // Hidden gives almost nothing on max approach rate, and more the lower it is
                if (approachRate <= 10.0)
                    visibilityBonus *= 1.025 + 0.03 * (10.0 - approachRate); // 3% for each AR below 10
                else if (approachRate > 10.0)
                    visibilityBonus *= 1.005 + 0.02 * (11.0 - Math.Min(11.0, approachRate)); // 2.5% at AR 10, 0.5% at AR 11
            }

            // Longer maps are worth more when Flashlight is applied. "Longer" means how many notes there are which can contribute to combo
            if (mods.Any(m => m is ModFlashlight))
            {
                int totalCombo = beatmap.GetMaxCombo();
                double flashlightLengthBonus =
                    1.15 * (0.975 + 0.14 * Math.Min(1.0, totalCombo / 2500.0) +
                            (totalCombo > 2500 ? Math.Log10(totalCombo / 2500.0) * 0.185 : 0.0));
                visibilityBonus *= flashlightLengthBonus;
            }

            return visibilityBonus;
        }

        private double calculateRateAdjustedApproachRate(double approachRate, double clockRate)
        {
            double preempt = IBeatmapDifficultyInfo.DifficultyRange(approachRate, CatchHitObject.PREEMPT_MAX, CatchHitObject.PREEMPT_MID, CatchHitObject.PREEMPT_MIN) / clockRate;
            return IBeatmapDifficultyInfo.InverseDifficultyRange(preempt, CatchHitObject.PREEMPT_MAX, CatchHitObject.PREEMPT_MID, CatchHitObject.PREEMPT_MIN);
        }

        protected override IEnumerable<DifficultyHitObject> CreateDifficultyHitObjects(IBeatmap beatmap, Mod[] mods)
        {
            CatchHitObject? lastObject = null;

            List<DifficultyHitObject> objects = new List<DifficultyHitObject>(beatmap.HitObjects.Count);
            List<Flow> flows = new List<Flow>();

            clockRate = ModUtils.CalculateRateWithMods(mods);

            float halfCatcherWidth = Catcher.CalculateCatchWidth(beatmap.Difficulty) * 0.5f;

            // For circle sizes above 6, reduce the catcher width further to simulate imperfect gameplay.
            halfCatcherWidth *= 1 - (Math.Max(0, beatmap.Difficulty.CircleSize - 6.0f) * 0.0625f);

            // In 2B beatmaps, it is possible that a normal Fruit is placed in the middle of a JuiceStream.
            foreach (var hitObject in CatchBeatmap.GetPalpableObjects(beatmap.HitObjects))
            {
                // We want to only consider fruits that contribute to the combo.
                if (hitObject is Banana || hitObject is TinyDroplet)
                    continue;

                if (lastObject != null)
                    objects.Add(new CatchDifficultyHitObject(hitObject, lastObject, clockRate, halfCatcherWidth, objects, objects.Count, flows));

                lastObject = hitObject;
            }

            return objects;
        }

        protected override Skill[] CreateSkills(IBeatmap beatmap, Mod[] mods)
        {
            return new Skill[]
            {
                new Movement(mods, beatmap.Difficulty.CircleSize),
            };
        }

        protected override Mod[] DifficultyAdjustmentMods => new Mod[]
        {
            new CatchModDoubleTime(),
            new CatchModHalfTime(),
            new CatchModHardRock(),
            new CatchModEasy(),
            new CatchModHidden(),
            new CatchModFlashlight(),
        };
    }
}
