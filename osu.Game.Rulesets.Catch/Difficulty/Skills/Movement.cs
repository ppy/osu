// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Game.Rulesets.Catch.Difficulty.Preprocessing;
using osu.Game.Rulesets.Catch.Difficulty.Evaluators;
using osu.Game.Rulesets.Difficulty.Aggregation;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Difficulty.Utils;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Rulesets.Catch.Difficulty.Skills
{
    public class Movement : StrainDecaySkill
    {
        protected override double SkillMultiplier => 1.0;
        protected override double StrainDecayBase => 0.05;

        protected override int SectionLength => 750;

        private readonly double circleSize;

        public float CumulativeDistance { get; private set; }

        public Movement(Mod[] mods, double circleSize)
            : base(mods)
        {
            this.circleSize = circleSize;
        }

        protected override double StrainValueOf(DifficultyHitObject current)
        {
            var catchCurrent = (CatchDifficultyHitObject)current;
            CumulativeDistance += Math.Abs(catchCurrent.Distance);

            return MovementEvaluator.EvaluateDifficultyOf(current, circleSize);
        }

        public override double DifficultyValue()
        {
            var peaks = GetCurrentStrainPeaks().ToList();

            if (ObjectDifficulties.Count == 0)
                return 0;

            // Difficulty reduction based on time: the earlier strain is, the easier it is to catch
            const double reduced_difficulty_sections = 40.0; // a total of 40 sections (equivalently: first 30 seconds) are affected
            const double reduced_difficulty_base_line = 0.5;
            const double reduced_difficulty_power = 0.5;

            for (int sectionCount = 0; sectionCount < Math.Min(reduced_difficulty_sections, peaks.Count); sectionCount++)
            {
                double scale = DiffUtils.Pow(Math.Min(1.0, sectionCount / reduced_difficulty_sections), reduced_difficulty_power);
                peaks[sectionCount] *= double.Lerp(reduced_difficulty_base_line, 1.0, scale);
            }

            (double difficulty, _) = HarmonicSeries.Aggregate(peaks, harmonicScale: 15, decayExponent: 0.7);

            return difficulty;
        }
    }
}
