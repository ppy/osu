// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Screens.RankingV2.Argon;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class PerformanceBreakdownChartV2 : StatisticItemPanel
    {
        private FillFlowContainer contentFlow = null!;
        private Container pieContainer = null!;
        private LoadingLayer loadingLayer = null!;
        private OsuSpriteText totalText = null!;
        private Box totalBar = null!;

        private const float pie_height = 200;
        private const float outer_diameter = 150;
        private const float text_radius = outer_diameter / 2 + 5;

        [Resolved]
        private OverlayColourProvider colourProvider { get; set; } = null!;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        [Resolved]
        private IBindable<PerformanceBreakdown?> performance { get; set; } = null!;

        public PerformanceBreakdownChartV2()
            : base(ResultsScreenStrings.PerformanceBreakdownPanelHeader)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Add(contentFlow = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(5),
                Alpha = 0,
                AlwaysPresent = true,
                Children =
                [
                    pieContainer = new Container
                    {
                        AutoSizeAxes = Axes.X,
                        Height = pie_height,
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        AutoSizeAxes = Axes.Y,
                        Children =
                        [
                            new OsuSpriteText
                            {
                                Anchor = Anchor.CentreLeft,
                                Origin = Anchor.CentreLeft,
                                Font = OsuFont.Style.Heading2,
                                Text = ResultsScreenStrings.PerformanceBreakdownAchievedPP,
                            },
                            totalText = new OsuSpriteText
                            {
                                Anchor = Anchor.CentreRight,
                                Origin = Anchor.CentreRight,
                                Font = OsuFont.Style.Heading2,
                            }
                        ]
                    },
                    new Container
                    {
                        RelativeSizeAxes = Axes.X,
                        Height = 10,
                        CornerRadius = 3,
                        Masking = true,
                        Children =
                        [
                            new Box
                            {
                                RelativeSizeAxes = Axes.Both,
                                Colour = colourProvider.Highlight1.Opacity(0.2f),
                            },
                            totalBar = new Box
                            {
                                RelativeSizeAxes = Axes.Both,
                                Colour = colourProvider.Highlight1,
                            }
                        ]
                    }
                ],
            });

            Add(loadingLayer = new LoadingLayer
            {
                RelativeSizeAxes = Axes.Both,
                State = { Value = Visibility.Visible, },
            });
        }

        protected override void LoadComplete()
        {
            performance.BindValueChanged(_ => SetPerformance(performance.Value), true);
        }

        protected void SetPerformance(PerformanceBreakdown? performanceBreakdown)
        {
            if (performanceBreakdown == null)
            {
                pieContainer.Height = pie_height;
                pieContainer.Clear();
                contentFlow.FadeOut(300, Easing.OutQuint);
                loadingLayer.Show();
                return;
            }

            var toLoad = new List<Drawable>
            {
                new Circle
                {
                    Size = new Vector2(outer_diameter),
                    Colour = colourProvider.Background4,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                }
            };

            var attributes = performanceBreakdown.Performance.GetAttributesForDisplay().ToDictionary(attr => attr.PropertyName);
            var perfectAttributes = performanceBreakdown.PerfectPerformance.GetAttributesForDisplay().ToDictionary(attr => attr.PropertyName);

            Debug.Assert(attributes.Keys.SequenceEqual(perfectAttributes.Keys));

            totalText.Text = LocalisableString.Interpolate($"{performanceBreakdown.Performance.Total:N0} / {performanceBreakdown.PerfectPerformance.Total:N0}pp");
            if (performanceBreakdown.PerfectPerformance.Total > 0)
                totalBar.Width = (float)(performanceBreakdown.Performance.Total / performanceBreakdown.PerfectPerformance.Total);
            else
                totalBar.Width = 1;

            if (performanceBreakdown.Performance.Total == performanceBreakdown.PerfectPerformance.Total)
                totalText.Colour = totalBar.Colour = ColourInfo.GradientVertical(ArgonTotalScorePanel.PERFECT_GRADIENT.TopLeft, ArgonTotalScorePanel.PERFECT_GRADIENT.BottomRight);
            else
            {
                totalText.Colour = Colour4.White;
                totalBar.Colour = colourProvider.Highlight1;
            }

            string[] keys = perfectAttributes.Where(kv => kv.Value.Value > 0 && kv.Key != nameof(PerformanceAttributes.Total)).Select(kv => kv.Key).Order().ToArray();

            if (keys.Length == 0)
            {
                pieContainer.Height = 0;
                pieContainer.Clear();
                reveal();
                return;
            }

            Colour4[] seriesColours =
            [
                colours.Pink1,
                colours.Blue1,
                colours.Lime1,
                colours.DarkOrange1,
                colours.Purple1,
                colours.Green1,
                colours.Orange1,
                colours.Red1,
            ];

            const float padding = 5;

            // if there is more than one slice present, move the slices away from the centre a little bit.
            float innerDiameter = keys.Length > 1 ? padding : 0;

            for (int i = 0; i < keys.Length; ++i)
            {
                string key = keys[i];
                var seriesColour = seriesColours[i % seriesColours.Length];
                float sliceProportion = 1f / keys.Length;
                float textRotationRadians = (2 * MathF.PI * (i + 0.5f) / keys.Length) - (MathF.PI / 2);
                float unitX = MathF.Cos(textRotationRadians);
                float unitY = MathF.Sin(textRotationRadians);
                double relativeValue = attributes[key].Value / perfectAttributes[key].Value;

                toLoad.Add(new CircularProgress
                {
                    Progress = sliceProportion,
                    Rotation = 360f * (i * sliceProportion),
                    Colour = seriesColour,
                    X = innerDiameter / 2 * unitX,
                    Y = innerDiameter / 2 * unitY,
                    Size = new Vector2((float)((outer_diameter - innerDiameter - padding) * relativeValue)),
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                });

                Anchor textAnchor = 0;
                textAnchor |= unitX switch
                {
                    < -0.33f => Anchor.x2,
                    > 0.33f => Anchor.x0,
                    _ => Anchor.x1,
                };
                textAnchor |= unitY switch
                {
                    < -0.33f => Anchor.y2,
                    > 0.33f => Anchor.y0,
                    _ => Anchor.y1,
                };

                toLoad.Add(new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = textAnchor,
                    X = unitX * text_radius,
                    Y = unitY * text_radius,
                    Colour = seriesColour,
                    Text = attributes[key].DisplayName,
                    Font = OsuFont.Style.Body.With(weight: FontWeight.SemiBold),
                });

                bool valueInsideSlice = relativeValue > 0.6;
                toLoad.Add(new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = valueInsideSlice ? Anchor.Centre : textAnchor,
                    Font = OsuFont.Style.Caption2,
                    Text = relativeValue.ToLocalisableString(@"P0"),
                    Colour = valueInsideSlice ? colourProvider.Background5 : seriesColour,
                    X = unitX * innerDiameter / 2 + unitX * (outer_diameter - innerDiameter) / 2 * (valueInsideSlice ? (float)relativeValue / 2 : (float)relativeValue + 0.04f),
                    Y = unitY * innerDiameter / 2 + unitY * (outer_diameter - innerDiameter) / 2 * (valueInsideSlice ? (float)relativeValue / 2 : (float)relativeValue + 0.04f),
                });
            }

            LoadComponentsAsync(toLoad, loaded =>
            {
                pieContainer.Height = pie_height;
                pieContainer.Clear();
                pieContainer.AddRange(loaded);

                reveal();
            });
        }

        private void reveal()
        {
            loadingLayer.Hide();
            contentFlow.FadeInFromZero(300, Easing.OutQuint);
        }
    }
}
