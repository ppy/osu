// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Difficulty.Utils;

namespace osu.Game.Rulesets.Difficulty.Aggregation
{
    public static class GeometricSeries
    {
        /// <summary>
        /// Geometric series (https://en.wikipedia.org/wiki/Geometric_series) summation
        /// </summary>
        /// <param name="difficulties">List of difficulties to sum.</param>
        /// <param name="decayWeight">Rate at which decay weight decreases as the index increases.</param>
        /// <returns>Summation result.</returns>
        public static double Aggregate(IEnumerable<double> difficulties, double decayWeight = 0.9)
        {
            double difficulty = 0;
            double weight = 1;

            // Difficulty is the weighted sum of the difficulties sorted from highest.
            // Sections with 0 strain are excluded to avoid worst-case time complexity of the following sort (e.g. /b/2351871).
            foreach (double strain in difficulties.Where(p => p > 0).OrderDescending())
            {
                difficulty += strain * weight;
                weight *= decayWeight;
            }

            return difficulty;
        }

        /// <summary>
        /// Continuous geometric series (https://en.wikipedia.org/wiki/Geometric_series) summation
        /// </summary>
        /// <param name="strains">List of strains to sum.</param>
        /// <param name="decayWeight">Rate at which decay weight decreases as the index increases.</param>
        /// <param name="maxSectionLength">Maximum possible strain section length.</param>
        /// <returns>Summation result.</returns>
        public static double AggregateStrains(IEnumerable<VariableLengthStrainSkill.StrainPeak> strains, double decayWeight = 0.9, int maxSectionLength = 400)
        {
            double difficulty = 0;
            double time = 0;

            // Difficulty is a continuous weighted sum of the sorted strains
            foreach (VariableLengthStrainSkill.StrainPeak strain in strains.Where(p => p.Value > 0).OrderByDescending(p => p.Value))
            {
                /* Weighting function can be thought of as:
                        b
                        ∫ DecayWeight^x dx
                        a
                    where a = startTime and b = endTime
                */
                double startTime = time;
                double endTime = time + strain.SectionLength / maxSectionLength;

                double weight = DiffUtils.Pow(decayWeight, startTime) - DiffUtils.Pow(decayWeight, endTime);

                difficulty += strain.Value * weight;
                time = endTime;
            }

            return difficulty / Math.Log(1 / decayWeight);
        }
    }
}
