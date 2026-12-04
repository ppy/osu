// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Utils;
using osu.Game.Overlays;
using osu.Game.Rulesets.Catch.Difficulty;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Taiko.Difficulty;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Tests.Resources;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneExtendedPerformanceBreakdownChart : OsuTestScene
    {
        [Cached]
        private OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        private int count = 6;

        [Test]
        public void TestAppearance()
        {
            TestPerformanceBreakdownChartV2 chart = null!;

            AddStep("create component", () =>
            {
                Child = chart = new TestPerformanceBreakdownChartV2();
            });

            AddStep("osu! example", () =>
            {
                var performance = new OsuPerformanceAttributes
                {
                    Aim = 1,
                    Speed = 2,
                    Accuracy = 3,
                    Flashlight = 4,
                    Reading = 5,
                    Total = 3.3,
                };
                var perfectPerformance = new OsuPerformanceAttributes
                {
                    Aim = 5,
                    Speed = 5,
                    Accuracy = 5,
                    Flashlight = 5,
                    Reading = 5,
                    Total = 5,
                };
                chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
            });
            AddStep("taiko example", () =>
            {
                var performance = new TaikoPerformanceAttributes
                {
                    Difficulty = 1,
                    Accuracy = 2,
                    Total = 3.3,
                };
                var perfectPerformance = new TaikoPerformanceAttributes
                {
                    Difficulty = 5,
                    Accuracy = 5,
                    Total = 5,
                };
                chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
            });
            AddStep("catch example", () =>
            {
                var performance = new CatchPerformanceAttributes
                {
                    Total = 3.3,
                };
                var perfectPerformance = new CatchPerformanceAttributes
                {
                    Total = 5,
                };
                chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
            });
            AddStep("mania example", () =>
            {
                var performance = new ManiaPerformanceAttributes
                {
                    Difficulty = 1,
                    Total = 3.3,
                };
                var perfectPerformance = new ManiaPerformanceAttributes
                {
                    Difficulty = 5,
                    Total = 5,
                };
                chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
            });

            AddSliderStep("pie count", 0, 10, 6, count =>
            {
                this.count = count;

                if (chart.IsNotNull())
                {
                    var performance = new TestPerformanceAttributes(count, RNG.NextDouble);
                    var perfectPerformance = new TestPerformanceAttributes(count, () => 1);
                    chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
                }
            });

            AddSliderStep("constant value", 0d, 1d, 0.5d, val =>
            {
                if (chart.IsNotNull())
                {
                    var performance = new TestPerformanceAttributes(count, () => val);
                    var perfectPerformance = new TestPerformanceAttributes(count, () => 1);
                    chart.SetPerformance(new PerformanceBreakdown(performance, perfectPerformance));
                }
            });
        }

        private partial class TestPerformanceBreakdownChartV2 : PerformanceBreakdownChartV2
        {
            public TestPerformanceBreakdownChartV2()
                : base(TestResources.CreateTestScoreInfo())
            {
                Anchor = Anchor.Centre;
                Origin = Anchor.Centre;
                Width = 0.7f;
            }

            public new void SetPerformance(PerformanceBreakdown performanceBreakdown) => base.SetPerformance(performanceBreakdown);
        }

        private class TestPerformanceAttributes : PerformanceAttributes
        {
            public int Count { get; }
            public Func<double> ValueGenerator { get; }

            public TestPerformanceAttributes(int count, Func<double> valueGenerator)
            {
                Count = count;
                ValueGenerator = valueGenerator;
            }

            public override IEnumerable<PerformanceDisplayAttribute> GetAttributesForDisplay()
            {
                foreach (var attr in base.GetAttributesForDisplay())
                    yield return attr;

                for (int i = 0; i < Count; ++i)
                    yield return new PerformanceDisplayAttribute($@"Attribute{i}", $@"Attribute #{i}", ValueGenerator.Invoke());
            }
        }
    }
}
