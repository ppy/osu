// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Beatmaps;
using osu.Game.Database;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays.SkinEditor;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Screens.RankingV2;
using osu.Game.Screens.RankingV2.Legacy;
using osu.Game.Skinning;
using osu.Game.Tests.Resources;
using osu.Game.Tests.Visual.Ranking;
using osuTK.Input;
using Realms;

namespace osu.Game.Tests.Visual.RankingV2
{
    public partial class TestSceneSoloResultsScreenV2 : ScreenTestScene
    {
        [Resolved]
        private RealmAccess realm { get; set; } = null!;

        [Resolved]
        private BeatmapManager beatmaps { get; set; } = null!;

        [Resolved]
        private SkinManager skins { get; set; } = null!;

        [Resolved]
        private RulesetStore rulesets { get; set; } = null!;

        private int onlineScoreID = 1;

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

        [Test]
        public void TestBasic()
        {
            AddStep("create screen", () =>
            {
                SoloResultsScreenV2 soloResults;
                SkinEditorOverlay skinEditor;

                skins.CurrentSkinInfo.SetDefault();

                LoadScreen(soloResults = new SoloResultsScreenV2(createTestScore())
                {
                    CanRetry = true,
                    AllowWatchingReplay = true,
                    IsLocalPlay = true,
                });
                // dodgy as hell but it's annoying to set this up otherwise.
                // TL;DR: the intention is to add the skin editor *outside* of the scaling container
                // but tricks like `base.Content.Add()` don't work here because that is *inside* the scaling container already
                // which makes the skin editor look broken
                ((Container)ScalingContainer.Parent!).Add(skinEditor = new SkinEditorOverlay(ScalingContainer));
                skinEditor.SetTarget(soloResults);

                soloResults.StartAnimating();
            });
        }

        [Test]
        public void TestStates()
        {
            SoloResultsScreenV2 soloResults = null!;
            SkinEditorOverlay skinEditor = null!;

            AddStep("create screen", () =>
            {
                var score = createTestScore();
                LoadScreen(soloResults = new SoloResultsScreenV2(score)
                {
                    CanRetry = true,
                    AllowWatchingReplay = true,
                    IsLocalPlay = true,
                });
                // dodgy as hell but it's annoying to set this up otherwise.
                // TL;DR: the intention is to add the skin editor *outside* of the scaling container
                // but tricks like `base.Content.Add()` don't work here because that is *inside* the scaling container already
                // which makes the skin editor look broken
                ((Container)ScalingContainer.Parent!).Add(skinEditor = new SkinEditorOverlay(ScalingContainer));
                skinEditor.SetTarget(soloResults);
            });
            AddStep("set argon skin", () => skins.CurrentSkinInfo.SetDefault());
            AddStep("set legacy skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("set retro skin", () => skins.CurrentSkinInfo.Value = skins.RetroSkin.SkinInfo);
            AddStep("start animating", () => soloResults.StartAnimating());
            AddStep("finish animating", () => soloResults.FinishAnimating());
            AddToggleStep("toggle skin editor", b => skinEditor.State.Value = b ? Visibility.Visible : Visibility.Hidden);
        }

        [Test]
        public void TestWatchReplayButtonAvailability()
        {
            SoloResultsScreenV2 soloResults = null!;

            AddStep("set legacy skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("create screen", () =>
            {
                var score = createTestScore();
                LoadScreen(soloResults = new SoloResultsScreenV2(score)
                {
                    CanRetry = true,
                    AllowWatchingReplay = true,
                    IsLocalPlay = true,
                });
            });
            AddUntilStep("legacy watch replay button visible", () => soloResults.ChildrenOfType<LegacyRankingWatchReplayButton>().SingleOrDefault()?.Alpha, () => Is.EqualTo(1));

            AddStep("scroll to more statistics", () => soloResults.SetExtendedView(ExtendedResultsView.MoreStatistics));
            AddUntilStep("watch replay button present and enabled", () => this.ChildrenOfType<ShearedButtonWithIcon>().Any(b => b.Text == ResultsScreenStrings.WatchReplayFooterButtonText && b.Enabled.Value));

            AddStep("scroll back up", () => soloResults.SetExtendedView(null));
            AddAssert("legacy watch replay button visible", () => soloResults.ChildrenOfType<LegacyRankingWatchReplayButton>().Single().Alpha, () => Is.EqualTo(1));
        }

        [Test]
        public void TestSpaceToScroll()
        {
            SoloResultsScreenV2 soloResults = null!;

            AddStep("set legacy skin", () => skins.CurrentSkinInfo.Value = skins.DefaultClassicSkin.SkinInfo);
            AddStep("create screen", () =>
            {
                var score = createTestScore();
                LoadScreen(soloResults = new SoloResultsScreenV2(score)
                {
                    CanRetry = true,
                    AllowWatchingReplay = true,
                    IsLocalPlay = true,
                });
            });
            AddUntilStep("legacy watch replay button visible", () => soloResults.ChildrenOfType<LegacyRankingWatchReplayButton>().SingleOrDefault()?.Alpha, () => Is.EqualTo(1));

            AddStep("press space", () => InputManager.PressKey(Key.Space));
            AddUntilStep("wait for scroll", () => soloResults.ChildrenOfType<UserTrackingScrollContainer>().Any());
            AddAssert("scrolled to more statistics", () =>
            {
                var scroll = soloResults.ChildrenOfType<UserTrackingScrollContainer>().First();
                return scroll.Current > SoloResultsScreenV2.SCROLL_THRESHOLD;
            });
        }

        private IScoreInfo createTestScore()
        {
            var rulesetInfo = rulesets.GetRuleset(RNG.Next(0, 4));
            var rulesetInstance = rulesetInfo!.CreateInstance();
            var score = TestResources.CreateTestScoreInfo(rulesetInfo);

            score.OnlineID = onlineScoreID++;
            score.HitEvents = TestSceneStatisticsPanel.CreatePositionDistributedHitEvents();
            score.Accuracy = RNG.NextDouble(0.7, 1);
            score.Rank = rulesetInstance.CreateScoreProcessor().RankFromScore(score.Accuracy, score.Statistics);
            score.PP = 138.4234;

            score.Statistics[HitResult.Miss] = RNG.NextBool() ? 2 : 0;
            score.TotalScore = RNG.Next(0, 1_200_001);

            score.BeatmapInfo = Beatmap.Value.BeatmapInfo;
            score.MaxCombo = RNG.NextBool() ? score.GetMaximumAchievableCombo() : 999;

            score.HasOnlineReplay = true;

            for (int i = 0; i < 500; ++i)
                score.HealthGraph.Add(new HealthValue(1500 * i, RNG.NextDouble()));

            return score;
        }
    }
}
