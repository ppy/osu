// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Effects;
using osu.Framework.Graphics.Shapes;
using osu.Game.Extensions;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Overlays;
using osu.Game.Resources.Localisation.Web;
using osu.Game.Screens.Select;
using osu.Game.Utils;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.OnlinePlay.Playlists
{
    public partial class PlaylistsLeaderboardScore
    {
        public partial class Tooltip : VisibilityContainer, ITooltip<TooltipData>
        {
            private const float spacing = 20f;

            private StatisticsPanel statisticsPanel = null!;
            private TotalScorePanel totalScorePanel = null!;

            [Cached]
            private readonly OverlayColourProvider colourProvider;

            public Tooltip(OverlayColourProvider colourProvider)
            {
                this.colourProvider = colourProvider;
            }

            [BackgroundDependencyLoader]
            private void load()
            {
                Width = 170;
                AutoSizeAxes = Axes.Y;

                InternalChild = new ReverseChildIDFillFlowContainer<Drawable>
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Spacing = new Vector2(0f, -spacing),
                    Children = new Drawable[]
                    {
                        statisticsPanel = new StatisticsPanel(),
                        totalScorePanel = new TotalScorePanel(),
                    },
                };
            }

            private TooltipData? lastContent;

            public void SetContent(TooltipData content)
            {
                if (lastContent != null && lastContent == content)
                    return;

                statisticsPanel.Content = content;
                totalScorePanel.Content = content;
                lastContent = content;
            }

            protected override void PopIn() => this.FadeIn(300, Easing.OutQuint);
            protected override void PopOut() => this.FadeOut(300, Easing.OutQuint);
            public void Move(Vector2 pos) => Position = pos;

            private partial class StatisticsPanel : CompositeDrawable
            {
                private FillFlowContainer statistics = null!;

                [Resolved]
                private OverlayColourProvider colourProvider { get; set; } = null!;

                public TooltipData Content
                {
                    set
                    {
                        statistics.Clear();

                        statistics.AddRange(new Drawable[]
                        {
                            new BeatmapLeaderboardScore.LeaderboardScoreTooltip.StatisticRow(RankingsStrings.StatPlayCount,
                                $"{value.Score.TotalAttempts}{(value.MaxAttempts != null ? "/" : "")}{value.MaxAttempts}"),
                            new BeatmapLeaderboardScore.LeaderboardScoreTooltip.StatisticRow("Completed Beatmaps", $"{value.Score.CompletedBeatmaps}/{value.TotalItems}"),
                            new BeatmapLeaderboardScore.LeaderboardScoreTooltip.StatisticRow(BeatmapsetsStrings.ShowScoreboardHeadersAccuracy, value.Score.Accuracy.FormatAccuracy()),
                        });
                    }
                }

                [BackgroundDependencyLoader]
                private void load()
                {
                    RelativeSizeAxes = Axes.X;
                    AutoSizeAxes = Axes.Y;
                    CornerRadius = corner_radius;
                    Masking = true;

                    EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Colour = Color4.Black.Opacity(0.25f),
                        Radius = 4f,
                    };

                    InternalChildren = new Drawable[]
                    {
                        new Box
                        {
                            Colour = colourProvider.Background3,
                            RelativeSizeAxes = Axes.Both,
                        },
                        new Container
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.TopCentre,
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            CornerRadius = corner_radius,
                            Masking = true,
                            Margin = new MarginPadding { Top = 4f },
                            Children = new Drawable[]
                            {
                                new Box
                                {
                                    RelativeSizeAxes = Axes.Both,
                                    Colour = colourProvider.Background3,
                                },
                                statistics = new FillFlowContainer
                                {
                                    RelativeSizeAxes = Axes.X,
                                    AutoSizeAxes = Axes.Y,
                                    Spacing = new Vector2(0f, 2f),
                                    Padding = new MarginPadding(8f),
                                },
                            },
                        },
                    };
                }
            }

            private partial class TotalScorePanel : CompositeDrawable
            {
                private Box rankBackground = null!;
                private OsuSpriteText totalScore = null!;

                public TooltipData Content
                {
                    set
                    {
                        rankBackground.Colour = ColourInfo.GradientVertical(
                            colourForScore(value.Score.Accuracy).Opacity(0f),
                            colourForScore(value.Score.Accuracy).Opacity(0.5f)
                        );
                        totalScore.Text = value.Score.TotalScore.ToStandardFormattedString(0);
                    }
                }

                [BackgroundDependencyLoader]
                private void load()
                {
                    RelativeSizeAxes = Axes.X;
                    AutoSizeAxes = Axes.Y;
                    CornerRadius = corner_radius;
                    Masking = true;

                    EdgeEffect = new EdgeEffectParameters
                    {
                        Type = EdgeEffectType.Shadow,
                        Colour = Color4.Black.Opacity(0.25f),
                        Radius = 4f,
                    };

                    InternalChildren = new Drawable[]
                    {
                        new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = Color4Extensions.FromHex("#353535"),
                        },
                        rankBackground = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                        totalScore = new OsuSpriteText
                        {
                            Anchor = Anchor.BottomCentre,
                            Origin = Anchor.BottomCentre,
                            Margin = new MarginPadding { Bottom = 10f, Top = 10f + spacing },
                            Font = OsuFont.Style.Subtitle.With(weight: FontWeight.Light, fixedWidth: true),
                            Spacing = new Vector2(-1.5f),
                            UseFullGlyphHeight = false,
                        },
                    };
                }
            }
        }

        public record TooltipData(APIUserScoreAggregate Score, int TotalItems, int? MaxAttempts);
    }
}
