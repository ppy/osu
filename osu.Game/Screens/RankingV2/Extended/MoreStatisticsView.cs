// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Game.Graphics.Containers;
using osu.Game.Screens.Footer;
using osuTK;

namespace osu.Game.Screens.RankingV2.Extended
{
    public partial class MoreStatisticsView : CompositeDrawable
    {
        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.Both;
            InternalChild = new OsuScrollContainer
            {
                RelativeSizeAxes = Axes.Both,
                Padding = new MarginPadding
                {
                    Top = 20,
                    Bottom = 20 + ScreenFooter.HEIGHT,
                    Horizontal = 30,
                },
                ScrollbarOverlapsContent = false,
                Child = new FillFlowContainer
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    Direction = FillDirection.Vertical,
                    Spacing = new Vector2(5),
                    Padding = new MarginPadding { Right = 5, },
                    Children =
                    [
                        new BeatmapInfoPanel(),
                        new PlayerInfoPanel(),
                        new ScoreInfoPanel(),
                    ],
                },
            };
        }
    }
}
