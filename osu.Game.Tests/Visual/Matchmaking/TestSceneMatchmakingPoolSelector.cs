// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Testing;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osu.Game.Online.Matchmaking;
using osu.Game.Overlays;
using osu.Game.Screens.OnlinePlay.Matchmaking.Queue;
using osuTK;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Matchmaking
{
    public partial class TestSceneMatchmakingPoolSelector : OsuManualInputManagerTestScene
    {
        private ScreenQueue.PoolSelector selector = null!;

        private readonly Bindable<bool> enabled = new Bindable<bool>(true);

        private readonly Bindable<MatchmakingPool?> selectedPool = new Bindable<MatchmakingPool?>();

        [Cached]
        private readonly OverlayColourProvider colourProvider = new OverlayColourProvider(OverlayColourScheme.Aquamarine);

        [SetUpSteps]
        public void SetUpSteps()
        {
            AddStep("add selector", () =>
            {
                Child = createSelector();
                selectedPool.Value = pools.First();
            });
        }

        [Test]
        public void TestEnabledState()
        {
            AddStep("enable", () => enabled.Value = true);

            attemptSelectPool(1);
            AddAssert("selected pool changed", () => selector.SelectedPool.Value, () => Is.EqualTo(pools[1]));
            AddStep("disable", () => enabled.Value = false);

            attemptSelectPool(2);
            AddAssert("selected pool did not change", () => selector.SelectedPool.Value, () => Is.EqualTo(pools[1]));
        }

        [Test]
        public void TestPoolNameLabel()
        {
            for (int i = 0; i < pools.Length; i++)
            {
                attemptSelectPool(i);
                assertPoolLabelText($"Pool {i}");
            }

            void assertPoolLabelText(string text) => AddAssert(
                $"pool label is {text}",
                () => this.ChildrenOfType<OsuSpriteText>().Single(t => t.Name == "Pool name").Text.ToString(),
                () => Is.EqualTo(text)
            );
        }

        [Test]
        public void TestSelectedIndicatorPositionRetainedAfterRecreate()
        {
            Vector2 position = Vector2.Zero;

            attemptSelectPool(2);
            AddWaitStep("wait for animations to complete", 3);
            AddStep("save indicator position", () => position = selector.ChildrenOfType<Circle>().Single(d => d.Name == "Selected pool indicator").Position);

            AddStep("recreate selector", () => Child = createSelector());
            AddWaitStep("wait for animations to complete", 3);
            AddAssert("indicator is in the same position", () => selector.ChildrenOfType<Circle>().Single(d => d.Name == "Selected pool indicator").Position.X, () => Is.EqualTo(position.X).Within(0.5));
        }

        private void attemptSelectPool(int index) => AddStep(
            $"attempt change to pool at index {index}",
            () =>
            {
                InputManager.MoveMouseTo(selector.ChildrenOfType<OsuAnimatedButton>().ElementAt(index));
                InputManager.Click(MouseButton.Left);
            });

        private Container createSelector() => new Container
        {
            RelativeSizeAxes = Axes.X,
            Height = 100,
            Anchor = Anchor.Centre,
            Origin = Anchor.Centre,
            Children = new Drawable[]
            {
                new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Colour = Color4.Black.Opacity(0.5f),
                },
                selector = new ScreenQueue.PoolSelector
                {
                    Enabled = { BindTarget = enabled },
                    AvailablePools = { Value = pools },
                    SelectedPool = { BindTarget = selectedPool },
                }
            },
        };

        private static readonly MatchmakingPool[] pools =
        [
            new MatchmakingPool { Id = 0, RulesetId = 0, Name = "Pool 0" },
            new MatchmakingPool { Id = 1, RulesetId = 1, Name = "Pool 1" },
            new MatchmakingPool { Id = 2, RulesetId = 2, Name = "Pool 2" },
            new MatchmakingPool { Id = 3, RulesetId = 3, Variant = 4, Name = "Pool 3" },
            new MatchmakingPool { Id = 4, RulesetId = 3, Variant = 7, Name = "Pool 4" },
        ];
    }
}
