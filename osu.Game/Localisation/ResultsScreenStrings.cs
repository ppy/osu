// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    public static class ResultsScreenStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.ResultsScreen";

        /// <summary>
        /// "Achieved on {0:g}"
        /// </summary>
        public static LocalisableString AchievedOnDate(DateTimeOffset? date) => new TranslatableString(getKey(@"achieved_on_date"), @"Achieved on {0:g}", date);

        /// <summary>
        /// "Performance points are not granted for this score because the beatmap is not ranked."
        /// </summary>
        public static LocalisableString NoPPForUnrankedBeatmaps => new TranslatableString(getKey(@"no_pp_for_unranked_beatmaps"), @"Performance points are not granted for this score because the beatmap is not ranked.");

        /// <summary>
        /// "Performance points are not granted for this score because of unranked mods."
        /// </summary>
        public static LocalisableString NoPPForUnrankedMods => new TranslatableString(getKey(@"no_pp_for_unranked_mods"), @"Performance points are not granted for this score because of unranked mods.");

        /// <summary>
        /// "Performance points are not granted for failed scores."
        /// </summary>
        public static LocalisableString NoPPForFailedScores => new TranslatableString(getKey(@"no_pp_for_failed_scores"), @"Performance points are not granted for failed scores.");

        /// <summary>
        /// "Performance"
        /// </summary>
        public static LocalisableString PerformancePointsHeader => new TranslatableString(getKey(@"performance_points_header"), @"Performance");

        /// <summary>
        /// "Perfect performance"
        /// </summary>
        public static LocalisableString PerfectPerformancePointsHeader => new TranslatableString(getKey(@"perfect_performance_points_header"), @"Perfect performance");

        /// <summary>
        /// "Personal best"
        /// </summary>
        public static LocalisableString PersonalBest => new TranslatableString(getKey(@"personal_best"), @"Personal best");

        /// <summary>
        /// "Accuracy:
        /// Error: {0:0.00}ms - {1:0.00}ms avg
        /// Unstable Rate: {2:0.00}"
        /// </summary>
        public static LocalisableString LegacyHealthGraphTooltipText(double earlyAverage, double lateAverage, double unstableRate) => new TranslatableString(getKey(@"legacy_health_graph_tooltip_text"), @"Accuracy:
Error: {0:0.00}ms - {1:0.00}ms avg
Unstable Rate: {2:0.00}", earlyAverage, lateAverage, unstableRate);

        /// <summary>
        /// "▼ Online Ranking ▼"
        /// </summary>
        public static LocalisableString LegacyOnlineRankingButtonText => new TranslatableString(getKey(@"legacy_online_ranking_button_text"), @"▼ Online Ranking ▼");

        /// <summary>
        /// "Ranking"
        /// </summary>
        public static LocalisableString RankingFooterButtonText => new TranslatableString(getKey(@"ranking_footer_button_text"), @"Ranking");

        /// <summary>
        /// "More statistics"
        /// </summary>
        public static LocalisableString MoreStatisticsFooterButtonText => new TranslatableString(getKey(@"more_statistics_footer_button_text"), @"More statistics");

        /// <summary>
        /// "Catalogue"
        /// </summary>
        public static LocalisableString CatalogueFooterButtonText => new TranslatableString(getKey(@"catalogue_footer_button_text"), @"Catalogue");

        /// <summary>
        /// "Watch replay"
        /// </summary>
        public static LocalisableString WatchReplayFooterButtonText => new TranslatableString(getKey(@"watch_replay_footer_button_text"), @"Watch replay");

        /// <summary>
        /// "Play again"
        /// </summary>
        public static LocalisableString PlayAgainFooterButtonText => new TranslatableString(getKey(@"play_again_footer_button_text"), @"Play again");

        /// <summary>
        /// "Multiplier"
        /// </summary>
        public static LocalisableString ModScoreMultiplierCaption => new TranslatableString(getKey(@"mod_score_multiplier_caption"), @"Multiplier");

        /// <summary>
        /// "Extended statistics are only available after watching a replay!"
        /// </summary>
        public static LocalisableString NoReplayDataPlaceholder => new TranslatableString(getKey(@"no_replay_data_placeholder"), @"Extended statistics are only available after watching a replay!");

        /// <summary>
        /// "Overall Ranking"
        /// </summary>
        public static LocalisableString GlobalStatisticsUpdatePanelHeader => new TranslatableString(getKey(@"global_statistics_update_panel_header"), @"Overall Ranking");

        /// <summary>
        /// "Timing"
        /// </summary>
        public static LocalisableString TimingStatisticsPanelHeader => new TranslatableString(getKey(@"timing_statistics_panel_header"), @"Timing");

        /// <summary>
        /// "Timing Distribution"
        /// </summary>
        public static LocalisableString TimingDistributionGraphPanelHeader => new TranslatableString(getKey(@"timing_distribution_graph_panel_header"), @"Timing Distribution");

        /// <summary>
        /// "Health"
        /// </summary>
        public static LocalisableString HealthGraphPanelHeader => new TranslatableString(getKey(@"health_graph_panel_header"), @"Health");

        /// <summary>
        /// "Performance Breakdown"
        /// </summary>
        public static LocalisableString PerformanceBreakdownPanelHeader => new TranslatableString(getKey(@"performance_breakdown_panel_header"), @"Performance Breakdown");

        /// <summary>
        /// "Achieved PP"
        /// </summary>
        public static LocalisableString PerformanceBreakdownAchievedPP => new TranslatableString(getKey(@"performance_breakdown_achieved_pp"), @"Achieved PP");

        /// <summary>
        /// "Rate the beatmap"
        /// </summary>
        public static LocalisableString RateBeatmapPanelHeader => new TranslatableString(getKey(@"rate_beatmap_panel_header"), @"Rate the beatmap");

        /// <summary>
        /// "Like"
        /// </summary>
        public static LocalisableString RateBeatmapPanelLike => new TranslatableString(getKey(@"rate_beatmap_panel_like"), @"Like");

        /// <summary>
        /// "Dislike"
        /// </summary>
        public static LocalisableString RateBeatmapPanelDislike => new TranslatableString(getKey(@"rate_beatmap_panel_dislike"), @"Dislike");

        /// <summary>
        /// "Favourite"
        /// </summary>
        public static LocalisableString RateBeatmapPanelFavourite => new TranslatableString(getKey(@"rate_beatmap_panel_favourite"), @"Favourite");

        /// <summary>
        /// "Cannot rate or favourite beatmaps which are not in a submitted state."
        /// </summary>
        public static LocalisableString RateBeatmapPanelCannotRateOffline => new TranslatableString(getKey(@"rate_beatmap_panel_cannot_rate_offline"), @"Cannot rate or favourite beatmaps which are not in a submitted state.");

        /// <summary>
        /// "There is no available replay for this score."
        /// </summary>
        public static LocalisableString NoAvailableReplay => new TranslatableString(getKey(@"no_available_replay"), @"There is no available replay for this score.");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
