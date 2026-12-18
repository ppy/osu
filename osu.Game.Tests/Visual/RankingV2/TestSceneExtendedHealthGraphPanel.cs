// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Collections.Generic;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Tests.Visual.Ranking;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneExtendedHealthGraphPanel : OsuTestScene
    {
        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("score with empty health graph", () => showScore(0));
            AddStep("score with 1 point on health graph", () => showScore(1));
            AddStep("score with 2 points on health graph", () => showScore(2));
            AddStep("score with many points on health graph", () => showScore(500));
        }

        private void showScore(int healthPoints = 30)
        {
            var graph = new List<HealthValue>();

            for (int i = 0; i < healthPoints; ++i)
                graph.Add(new HealthValue(1500 * i, RNG.NextDouble(0.8, 1)));

            var score = new ScoreInfo
            {
                HealthGraph = graph,
                HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents(),
            };

            Child = new HealthGraphPanel(score);
        }
    }
}
