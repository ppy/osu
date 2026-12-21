// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Game.Configuration;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Localisation.SkinComponents;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Rulesets;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;
using osu.Game.Scoring.Legacy;
using osu.Game.Utils;

namespace osu.Game.Skinning.Components
{
    [UsedImplicitly]
    public partial class ScoreAttributeText : FontAdjustableSkinComponent
    {
        public const float DEFAULT_TEXT_SIZE = 40;

        [SettingSource(typeof(BeatmapAttributeTextStrings), nameof(BeatmapAttributeTextStrings.Attribute))]
        public Bindable<ScoreAttribute> Attribute { get; } = new Bindable<ScoreAttribute>();

        [SettingSource(typeof(BeatmapAttributeTextStrings), nameof(BeatmapAttributeTextStrings.Template), nameof(BeatmapAttributeTextStrings.TemplateDescription))]
        public Bindable<string> Template { get; } = new Bindable<string>("{Label}: {Value}");

        [Resolved]
        private IBindable<IScoreInfo> score { get; set; } = null!;

        [Resolved]
        private IBindable<PerformanceBreakdown?>? performanceBreakdown { get; set; }

        private readonly Bindable<ScoringMode> scoringMode = new Bindable<ScoringMode>();
        private readonly Bindable<bool> prefer24HourTime = new BindableBool();
        private readonly OsuSpriteText text;

        public ScoreAttributeText()
        {
            AutoSizeAxes = Axes.Both;

            InternalChildren = new Drawable[]
            {
                text = new OsuSpriteText
                {
                    Anchor = Anchor.CentreLeft,
                    Origin = Anchor.CentreLeft,
                }
            };
        }

        [BackgroundDependencyLoader]
        private void load(OsuConfigManager configManager)
        {
            configManager.BindWith(OsuSetting.ScoreDisplayMode, scoringMode);
            configManager.BindWith(OsuSetting.Prefer24HourTime, prefer24HourTime);
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            Attribute.BindValueChanged(_ => updateText());
            Template.BindValueChanged(_ => updateText());

            score.BindValueChanged(_ => updateText());
            scoringMode.BindValueChanged(_ => updateText());
            prefer24HourTime.BindValueChanged(_ => updateText());
            performanceBreakdown?.BindValueChanged(_ => updateText());
            updateText();
        }

        private void updateText()
        {
            var ruleset = score.Value.Ruleset.CreateInstance();

            string numberedTemplate = Template.Value
                                              .Replace("{", "{{")
                                              .Replace("}", "}}")
                                              .Replace(@"{{Label}}", "{0}")
                                              .Replace(@"{{Value}}", "{1}");

            List<object?> values = new List<object?>
            {
                getLabelString(Attribute.Value),
                getValueString(Attribute.Value, ruleset)
            };

            foreach (var type in Enum.GetValues<ScoreAttribute>())
            {
                string replaced = numberedTemplate.Replace($@"{{{{{type}}}}}", $@"{{{values.Count}}}");

                if (numberedTemplate != replaced)
                {
                    numberedTemplate = replaced;
                    values.Add(getValueString(type, ruleset));
                }
            }

            foreach (var type in Enum.GetValues<HitResult>())
            {
                string replaced = numberedTemplate.Replace($@"{{{{{type}Label}}}}", $@"{{{values.Count}}}");

                if (numberedTemplate != replaced)
                {
                    numberedTemplate = replaced;
                    values.Add(ruleset.GetDisplayNameForHitResult(type));
                }

                replaced = numberedTemplate.Replace($@"{{{{{type}}}}}", $@"{{{values.Count}}}");

                if (numberedTemplate != replaced)
                {
                    numberedTemplate = replaced;
                    values.Add(score.Value.Statistics.GetValueOrDefault(type).ToLocalisableString(@"N0"));
                }

                replaced = numberedTemplate.Replace($@"{{{{{type}Max}}}}", $@"{{{values.Count}}}");

                if (numberedTemplate != replaced)
                {
                    numberedTemplate = replaced;
                    values.Add(score.Value.MaximumStatistics.GetValueOrDefault(type).ToLocalisableString(@"N0"));
                }
            }

            text.Text = LocalisableString.Format(numberedTemplate, values.ToArray());
        }

        private LocalisableString getLabelString(ScoreAttribute attribute)
        {
            switch (attribute)
            {
                case ScoreAttribute.Username:
                    return ScoresStrings.ShowPlayerBy;

                case ScoreAttribute.TotalScore:
                    return BeatmapsetsStrings.ShowScoreboardHeadersScoreTotal;

                case ScoreAttribute.MaxCombo:
                    return BeatmapsetsStrings.ShowScoreboardHeadersCombo;

                case ScoreAttribute.Accuracy:
                    return BeatmapsetsStrings.ShowScoreboardHeadersAccuracy;

                case ScoreAttribute.Date:
                    return BeatmapLeaderboardWedgeStrings.Date;

                case ScoreAttribute.PP:
                    return ResultsScreenStrings.PerformancePointsHeader;

                case ScoreAttribute.Rank:
                    return BeatmapsetsStrings.ShowScoreboardHeadersRank;

                case ScoreAttribute.Mods:
                    return BeatmapsetsStrings.ShowScoreboardHeadersMods;

                case ScoreAttribute.MaxPP:
                    return ResultsScreenStrings.PerfectPerformancePointsHeader;

                default:
                    return string.Empty;
            }
        }

        private LocalisableString getValueString(ScoreAttribute attribute, Ruleset ruleset)
        {
            switch (attribute)
            {
                case ScoreAttribute.Username:
                    return score.Value.User.Username;

                case ScoreAttribute.TotalScore:
                    return score.Value.GetDisplayScore(scoringMode.Value).ToLocalisableString(@"N0");

                case ScoreAttribute.MaxCombo:
                    return $@"{score.Value.MaxCombo:N0}x";

                case ScoreAttribute.Accuracy:
                    return score.Value.Accuracy.FormatAccuracy();

                case ScoreAttribute.Date:
                    return score.Value.Date.ToLocalTime().ToLocalisableString(prefer24HourTime.Value ? @"d MMMM yyyy HH:mm:ss" : @"d MMMM yyyy h:mm:ss tt");

                case ScoreAttribute.PP:
                    double? pp = performanceBreakdown?.Value?.Performance.Total ?? score.Value.PP;
                    return pp != null ? LocalisableString.Interpolate($@"{(int)Math.Round(pp.Value, MidpointRounding.AwayFromZero)}pp") : "-";

                case ScoreAttribute.Rank:
                    return score.Value.Rank.ToLocalisableString();

                case ScoreAttribute.Mods:
                    var mods = score.Value.Mods.Select(m => m.ToMod(ruleset));
                    return formatMods(mods);

                case ScoreAttribute.MaxPP:
                    double? maxPP = performanceBreakdown?.Value?.PerfectPerformance.Total;
                    return maxPP != null ? LocalisableString.Interpolate($@"{(int)Math.Round(maxPP.Value, MidpointRounding.AwayFromZero)}pp") : "-";

                default:
                    return string.Empty;
            }
        }

        private static LocalisableString formatMods(IEnumerable<Mod> mods)
        {
            var parts = new List<LocalisableString>();

            foreach (var mod in mods.AsOrdered())
            {
                if (parts.Count > 0)
                    parts.Add(", ");

                parts.Add(mod.Acronym);

                if (!mod.UsesDefaultConfiguration)
                {
                    parts.Add(" (");

                    var settings = mod.SettingDescription.ToArray();

                    for (int i = 0; i < settings.Length; ++i)
                    {
                        if (i > 0)
                            parts.Add(", ");

                        var setting = settings[i];
                        parts.Add(setting.setting);
                        parts.Add(": ");
                        parts.Add(setting.value);
                    }

                    parts.Add(")");
                }
            }

            return LocalisableString.Concat(parts.ToArray());
        }

        protected override void SetFont(FontUsage font) => text.Font = font.With(size: DEFAULT_TEXT_SIZE);

        protected override void SetTextColour(Colour4 textColour) => text.Colour = textColour;
    }

    // WARNING: DO NOT ADD ANY VALUES TO THIS ENUM ANYWHERE ELSE THAN AT THE END.
    // Doing so will break existing user skins.
    public enum ScoreAttribute
    {
        Username,
        TotalScore,
        MaxCombo,
        Accuracy,
        Date,
        PP,
        Rank,
        Mods,
        MaxPP,
    }
}
