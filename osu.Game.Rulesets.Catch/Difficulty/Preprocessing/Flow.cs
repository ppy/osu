// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Rulesets.Catch.Difficulty.Preprocessing
{
    public class Flow
    {
        private readonly IReadOnlyList<Flow> flows;
        private readonly List<CatchDifficultyHitObject> hitObjects;

        public readonly int Index;
        public readonly Direction MovementDirection;

        public float DistanceMoved { get; private set; }
        public double StrainTime { get; private set; }

        public Flow(List<CatchDifficultyHitObject> hitObjects, List<Flow> flows, int index)
        {
            this.flows = flows;
            this.hitObjects = hitObjects;
            Index = index;
            MovementDirection = hitObjects[0].MovementDirection;
            updateProperties();
        }

        public void Add(CatchDifficultyHitObject hitObject)
        {
            hitObjects.Add(hitObject);
            updateProperties();
        }

        private void updateProperties()
        {
            DistanceMoved = hitObjects.Aggregate(0.0f, (acc, h) => acc + h.DistanceMoved);
            // Every strain interval is hard capped at the equivalent of 375 BPM streaming speed as a safety measure
            StrainTime = Math.Max(hitObjects.Aggregate(0.0, (acc, h) => acc + h.DeltaTime), 40);
        }

        /// <summary>
        /// Return whether a <see cref="CatchDifficultyHitObject"/> is the first hit object of the <see cref="Flow"/>.
        /// </summary>
        /// <remarks>
        /// Effectively represents whether the previous object is a direction change.
        /// </remarks>
        public bool IsFirst(CatchDifficultyHitObject hitObject) => hitObject.Index == hitObjects[0].Index;

        public Flow? Previous(int backwardsIndex)
        {
            int index = Index - (backwardsIndex + 1);
            return index >= 0 && index < flows.Count ? flows[index] : null;
        }

        public Flow? Next(int forwardsIndex)
        {
            int index = Index + (forwardsIndex + 1);
            return index >= 0 && index < flows.Count ? flows[index] : null;
        }
    }
}
