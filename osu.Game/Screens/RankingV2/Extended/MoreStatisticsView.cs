// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class MoreStatisticsView : CompositeDrawable
    {
        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.X;
            AutoSizeAxes = Axes.Y;
            InternalChild = new FillFlowContainer
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(5),
                Padding = new MarginPadding
                {
                    Horizontal = 30,
                    Vertical = 20,
                },
                Children =
                [
                    new BeatmapInfoPanel(),
                    new PlayerInfoPanel(),
                    new ScoreInfoPanel(),
                ],
            };
        }
    }
}
