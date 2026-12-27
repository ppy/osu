// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Extensions.LocalisationExtensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Lines;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Layout;
using osu.Framework.Utils;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Localisation;
using osu.Game.Scoring;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class HealthGraphPanel : StatisticItemPanel
    {
        private readonly IScoreWithReplayData scoreWithReplayData;

        private Container graphContainer = null!;
        private SmoothPath? path;

        private readonly List<Vector2> vertices = [];

        private readonly LayoutValue pathCached = new LayoutValue(Invalidation.DrawSize);

        public HealthGraphPanel(IScoreWithReplayData scoreWithReplayData)
            : base(ResultsScreenStrings.HealthGraphPanelHeader)
        {
            this.scoreWithReplayData = scoreWithReplayData;

            AddLayout(pathCached);
        }

        [BackgroundDependencyLoader]
        private void load(OsuColour colours)
        {
            Children = new Drawable[]
            {
                new Container
                {
                    RelativeSizeAxes = Axes.X,
                    Height = 200,
                    Padding = new MarginPadding { Vertical = 5, },
                    Children = new Drawable[]
                    {
                        graphContainer = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding
                            {
                                Left = 40,
                            },
                        },
                        new OsuSpriteText
                        {
                            Text = 1.ToLocalisableString(@"P0"),
                            Colour = colours.Yellow,
                            Origin = Anchor.CentreLeft,
                            RelativePositionAxes = Axes.Both,
                        },
                        new OsuSpriteText
                        {
                            Text = 0.5.ToLocalisableString(@"P0"),
                            Colour = Interpolation.ValueAt(0.5, colours.Yellow, colours.Red, 0, 1),
                            Origin = Anchor.CentreLeft,
                            RelativePositionAxes = Axes.Both,
                            Y = 0.5f,
                        },
                        new OsuSpriteText
                        {
                            Text = 0.ToLocalisableString(@"P0"),
                            Colour = colours.Red,
                            Origin = Anchor.CentreLeft,
                            RelativePositionAxes = Axes.Both,
                            Y = 1,
                        },
                    },
                },
            };

            for (int i = 0; i <= 4; ++i)
            {
                graphContainer.Add(new Circle
                {
                    RelativeSizeAxes = Axes.X,
                    Height = i % 2 == 0 ? 2 : 1.5f,
                    Alpha = i % 2 == 0 ? 0.5f : 0.25f,
                    Colour = Interpolation.ValueAt((float)i / 4, colours.Yellow, colours.Red, 0, 1),
                    RelativePositionAxes = Axes.Y,
                    Y = (float)i / 4,
                });
            }

            var hpGraph = scoreWithReplayData.HealthGraph;
            if (hpGraph.Count == 0)
                return;

            double minTime = hpGraph.Min(hv => hv.Time);
            double maxTime = hpGraph.Max(hv => hv.Time);
            double timeRange = Math.Max(maxTime - minTime, 1);

            double minHealth = hpGraph.Min(hv => hv.Health);
            double maxHealth = hpGraph.Max(hv => hv.Health);

            Colour4 minHealthColour = Interpolation.ValueAt(minHealth, colours.Red, colours.Yellow, 0, 1);
            Colour4 maxHealthColour = Interpolation.ValueAt(maxHealth, colours.Red, colours.Yellow, 0, 1);

            graphContainer.Add(path = new SmoothPath
            {
                Colour = ColourInfo.GradientVertical(maxHealthColour, minHealthColour),
                PathRadius = 1.5f,
            });

            for (int i = 0; i < hpGraph.Count; ++i)
            {
                var point = hpGraph[i];
                vertices.Add(new Vector2((float)((point.Time - minTime) / timeRange), 1 - (float)point.Health));
            }
        }

        protected override void Update()
        {
            base.Update();

            if (path != null && !pathCached.IsValid)
            {
                path.ClearVertices();

                foreach (var vertex in vertices)
                    path.AddVertex(vertex * graphContainer.ChildSize);

                path.OriginPosition = path.PositionInBoundingBox(new Vector2());

                pathCached.Validate();
            }
        }
    }
}
