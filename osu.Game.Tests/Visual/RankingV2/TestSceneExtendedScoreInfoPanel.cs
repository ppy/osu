// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.ObjectExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Configuration;
using osu.Game.Database;
using osu.Game.Online;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Catch;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mania;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Osu;
using osu.Game.Rulesets.Osu.Difficulty;
using osu.Game.Rulesets.Osu.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Rulesets.Taiko;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2.Extended;
using osu.Game.Tests.Visual.Ranking;
using osu.Game.Users;
using Realms;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneExtendedScoreInfoPanel : OsuTestScene
    {
        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Cached(typeof(IBindable<IScoreInfo>))]
        private readonly Bindable<IScoreInfo> score = new Bindable<IScoreInfo>();

        [Cached(typeof(IBindable<ScoreBasedUserStatisticsUpdate>))]
        private readonly Bindable<ScoreBasedUserStatisticsUpdate?> statisticsUpdate = new Bindable<ScoreBasedUserStatisticsUpdate?>();

        [Cached(typeof(IBindable<PerformanceBreakdown?>))]
        private readonly Bindable<PerformanceBreakdown?> breakdown = new Bindable<PerformanceBreakdown?>();

        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Blue);

        private readonly Bindable<ScoringMode> scoringMode = new Bindable<ScoringMode>();

        private ScoreInfoPanel panel = null!;

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager configManager)
        {
            configManager.BindWith(OsuSetting.ScoreDisplayMode, scoringMode);
            Dependencies.Cache(Realm);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            realm.Run(r =>
            {
                var beatmapInfo = r.All<BeatmapInfo>()
                                   .Filter($"{nameof(BeatmapInfo.Ruleset)}.{nameof(RulesetInfo.OnlineID)} = $0 AND {nameof(BeatmapInfo.StatusInt)} = 1", 0)
                                   .FirstOrDefault();

                if (beatmapInfo != null)
                    Beatmap.Value = beatmaps.GetWorkingBeatmap(beatmapInfo);
            });
        }

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("set score", () => setScore(new OsuRuleset().RulesetInfo));

            AddStep("create component", () => Child = new Container
            {
                RelativeSizeAxes = Axes.X,
                Width = 0.9f,
                AutoSizeAxes = Axes.Y,
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                Children =
                [
                    panel = new ScoreInfoPanel()
                ],
            });
        }

        [Test]
        public void TestAppearance()
        {
            AddToggleStep("toggle classic scoring mode", b =>
            {
                scoringMode.Value = b ? ScoringMode.Classic : ScoringMode.Standardised;
            });
            AddToggleStep("toggle global statistics", b =>
            {
                if (panel.IsNotNull())
                    panel.ShowGlobalStatistics.Value = b;
            });
            AddStep("osu! ruleset", () => setScore(new OsuRuleset().RulesetInfo, s =>
            {
                s.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
            }));
            AddStep("taiko ruleset", () => setScore(new TaikoRuleset().RulesetInfo, s =>
            {
                s.Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1403,
                    [HitResult.Ok] = 250,
                    [HitResult.Miss] = 17,
                    [HitResult.LargeBonus] = 33,
                    [HitResult.SmallBonus] = 15,
                };
                s.MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1670,
                    [HitResult.LargeBonus] = 45,
                    [HitResult.SmallBonus] = 18
                };
            }));
            AddStep("catch ruleset", () => setScore(new CatchRuleset().RulesetInfo, s =>
            {
                s.Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1489,
                    [HitResult.Miss] = 124,
                    [HitResult.LargeTickHit] = 180,
                    [HitResult.SmallTickHit] = 504,
                    [HitResult.LargeBonus] = 81,
                };
                s.MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1613,
                    [HitResult.LargeTickHit] = 202,
                    [HitResult.SmallTickHit] = 763,
                    [HitResult.LargeBonus] = 101,
                };
            }));
            AddStep("mania ruleset", () => setScore(new ManiaRuleset().RulesetInfo, s =>
            {
                s.Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Perfect] = 500,
                    [HitResult.Great] = 1000,
                    [HitResult.Good] = 200,
                    [HitResult.Ok] = 100,
                    [HitResult.Meh] = 50,
                    [HitResult.Miss] = 25
                };
                s.MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1875,
                };
            }));

            AddStep("no hit events", () => setScore(new OsuRuleset().RulesetInfo, s => s.HitEvents = []));
            AddStep("no mods", () => setScore(new OsuRuleset().RulesetInfo, s => s.Mods = []));
            AddStep("mods with settings", () => setScore(new OsuRuleset().RulesetInfo, s => s.Mods = new Mod[]
            {
                new OsuModDifficultyAdjust { CircleSize = { Value = 3 } },
                new OsuModDoubleTime { SpeedChange = { Value = 1.3 } },
            }));
            AddStep("many mods", () => setScore(new OsuRuleset().RulesetInfo, s => s.Mods = new Mod[]
            {
                new OsuModNoFail(),
                new OsuModHardRock(),
                new OsuModHidden(),
                new OsuModFlashlight(),
                new OsuModStrictTracking(),
                new OsuModSpunOut(),
                new OsuModRandom { Seed = { Value = 1337 } },
                new OsuModSingleTap(),
                new OsuModBubbles(),
                new OsuModDeflate(),
                new ModWindUp(),
                new OsuModMuted(),
                new OsuModNoScope(),
                new OsuModSynesthesia(),
                new OsuModTransform(),
            }));

            AddStep("limited range of health", () => setScore(new OsuRuleset().RulesetInfo, s =>
            {
                var graph = new List<HealthValue>();

                for (int i = 0; i < 300; ++i)
                    graph.Add(new HealthValue(1000 * i, RNG.NextDouble(0.3, 0.7)));

                s.HealthGraph = graph;
            }));
        }

        private void setScore(RulesetInfo ruleset, Action<ScoreInfo>? setUp = null)
        {
            var newScore = new ScoreInfo
            {
                BeatmapInfo = Beatmap.Value.BeatmapInfo,
                Ruleset = ruleset,
                Accuracy = 0.8475,
                MaxCombo = 727,
                PP = 1003.234,
                TotalScore = 1_123_456,
                Statistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1343,
                    [HitResult.Ok] = 443,
                    [HitResult.Meh] = 12,
                    [HitResult.Miss] = 3,
                    [HitResult.LargeTickHit] = 78,
                    [HitResult.LargeTickMiss] = 3,
                    [HitResult.SmallTickHit] = 44,
                    [HitResult.SmallTickMiss] = 10,
                    [HitResult.LargeBonus] = 10,
                    [HitResult.IgnoreMiss] = 3,
                },
                MaximumStatistics = new Dictionary<HitResult, int>
                {
                    [HitResult.Great] = 1801,
                    [HitResult.LargeTickHit] = 81,
                    [HitResult.SmallTickHit] = 54,
                    [HitResult.LargeBonus] = 13,
                },
                Mods = [new OsuModHidden(), new OsuModDoubleTime()],
                HitEvents = TestSceneHitEventTimingDistributionGraph.CreateDistributedHitEvents(RNG.NextDouble(-30, 30), RNG.NextDouble(10, 50)),
            };

            var graph = new List<HealthValue>();

            for (int i = 0; i < 300; ++i)
                graph.Add(new HealthValue(1000 * i, RNG.NextDouble()));

            newScore.HealthGraph = graph;

            setUp?.Invoke(newScore);

            score.Value = newScore;

            statisticsUpdate.Value = new ScoreBasedUserStatisticsUpdate(newScore,
                new UserStatistics
                {
                    GlobalRank = 38000,
                    PP = 2134,
                    RankedScore = 213_123_849_912,
                    Accuracy = 98.5,
                    TotalScore = 128_749_597_923,
                    MaxCombo = 1233,
                }, new UserStatistics
                {
                    GlobalRank = 36000,
                    PP = (decimal)2134.5,
                    RankedScore = 268_609_460_849,
                    Accuracy = 98.4,
                    TotalScore = 135_563_899_608,
                    MaxCombo = 1233,
                });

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
            breakdown.Value = new PerformanceBreakdown(performance, perfectPerformance);
        }
    }
}
