// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Utils;
using osu.Game.Rulesets.Mania.Difficulty.Preprocessing;

namespace osu.Game.Rulesets.Mania.Difficulty.Evaluators
{
    public static class IndividualStrainEvaluator
    {
        public static double EvaluateDifficultyOf(ManiaDifficultyHitObject current)
        {
            double startTime = current.StartTime;
            double endTime = current.EndTime;

            double holdFactor = 1.0; // Factor to all additional strains in case something else is held

            // We award a bonus if this note starts and ends before the end of another hold note.
            foreach (var previous in current.PreviousHitObjects)
            {
                if (previous is null)
                    continue;

                if (Precision.DefinitelyBigger(previous.EndTime, endTime, 1) &&
                    Precision.DefinitelyBigger(startTime, previous.StartTime, 1))
                {
                    holdFactor = 1.25;
                    break;
                }
            }

            return 2.0 * holdFactor;
        }
    }
}
