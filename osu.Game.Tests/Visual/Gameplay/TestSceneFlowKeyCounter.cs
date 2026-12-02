// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Audio.Track;
using osu.Framework.Graphics;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.HUD;
using osuTK.Graphics;
using osuTK.Input;

namespace osu.Game.Tests.Visual.Gameplay
{
    public partial class TestSceneFlowKeyCounter : OsuManualInputManagerTestScene
    {
        public TestSceneFlowKeyCounter()
        {
            FlowKeyCounter counter;
            GameplayClockContainer gameplayClock;

            var trigger = new TestSceneKeyCounter.KeyCounterKeyboardTrigger(Key.X)
            {
                HandleRepeats = false,
            };

            Children = new Drawable[]
            {
                trigger,
                gameplayClock = new GameplayClockContainer(new TrackVirtual(60000), false, false)
                {
                    RelativeSizeAxes = Axes.None,
                    Height = 200,
                    AutoSizeAxes = Axes.X,
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Child = counter = new FlowKeyCounter(trigger)
                    {
                        Anchor = Anchor.Centre,
                        Origin = Anchor.Centre,
                    }
                }
            };

            AddStep("start gameplay clock", () => gameplayClock.Start());
            AddSliderStep("flow duration", 250f, 2000f, 500f, duration => counter.FlowDuration.Value = duration);
            AddToggleStep("hide trigger name", hidden => counter.ShowTriggerName.Value = !hidden);
            AddStep("color to red", () => counter.AccentColour.Value = Color4.Red);
            AddStep("color to white", () => counter.AccentColour.Value = Color4.White);
            AddStep("rotate counter", () => counter.Rotation = 30);

            AddStep("press X", () => InputManager.PressKey(Key.X));
            AddWaitStep("wait", 2);
            AddStep("release X", () => InputManager.ReleaseKey(Key.X));

            AddStep("press X", () => InputManager.PressKey(Key.X));
            AddStep("release X", () => InputManager.ReleaseKey(Key.X));
            AddStep("press X", () => InputManager.PressKey(Key.X));
            AddStep("release X", () => InputManager.ReleaseKey(Key.X));
        }
    }
}
