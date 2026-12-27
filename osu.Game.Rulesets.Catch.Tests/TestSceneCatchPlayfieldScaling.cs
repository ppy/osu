// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Graphics.Primitives;
using osu.Framework.Testing;
using osu.Framework.Utils;
using osu.Game.Configuration;
using osu.Game.Rulesets.Catch.UI;

namespace osu.Game.Rulesets.Catch.Tests
{
    [TestFixture]
    public partial class TestSceneCatchPlayfieldScaling : TestSceneCatchPlayer
    {
        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        [Test]
        public void TestPlayfieldScreenSizeBoundsNotAffectedByUIScaling()
        {
            Quad bounds = new Quad();

            AddStep("reset ui scale", () =>
            {
                // For confusing reasons, *some* of the screen may abide by the test-browser-global config,
                // and *some* of it abides by the test-local config.
                // Which element gets affected by which depends on when its nearest `ScalingContainer` parent was loaded.
                // This is a horrible mess to untangle, and this is a critical test for gameplay fairness,
                // so for now breaths are held and noses are squeezed.
                config.SetValue(OsuSetting.UIScale, 1f);
                LocalConfig.SetValue(OsuSetting.UIScale, 1f);
            });
            AddWaitStep("wait for application", 3);
            AddStep("store ssdq", () => bounds = Player.ChildrenOfType<CatchPlayfield>().Single().ScreenSpaceDrawQuad);

            AddStep("set minimum ui scale", () =>
            {
                config.SetValue(OsuSetting.UIScale, 0.8f);
                LocalConfig.SetValue(OsuSetting.UIScale, 0.8f);
            });
            AddWaitStep("wait for application", 3);
            AddAssert("quad unchanged", () => quadUnchanged(Player.ChildrenOfType<CatchPlayfield>().Single().ScreenSpaceDrawQuad));

            AddStep("set maximum ui scale", () =>
            {
                config.SetValue(OsuSetting.UIScale, 1.6f);
                LocalConfig.SetValue(OsuSetting.UIScale, 1.6f);
            });
            AddWaitStep("wait for application", 3);
            AddAssert("quad unchanged", () => quadUnchanged(Player.ChildrenOfType<CatchPlayfield>().Single().ScreenSpaceDrawQuad));

            bool quadUnchanged(Quad quad)
                => Precision.AlmostEquals(bounds.BottomLeft, quad.BottomLeft)
                   && Precision.AlmostEquals(bounds.BottomRight, quad.BottomRight)
                   && Precision.AlmostEquals(bounds.TopLeft, quad.TopLeft)
                   && Precision.AlmostEquals(bounds.TopRight, quad.TopRight);
        }
    }
}
