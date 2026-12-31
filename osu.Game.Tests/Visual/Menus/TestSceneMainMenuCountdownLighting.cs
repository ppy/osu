// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using NUnit.Framework;
using osu.Game.Seasonal;

namespace osu.Game.Tests.Visual.Menus
{
    public partial class TestSceneMainMenuCountdownLighting : OsuTestScene
    {
        [TestCase(60)]
        [TestCase(10)]
        [TestCase(0)]
        [TestCase(70)]
        public void TestFromOffset(int seconds)
        {
            AddStep($"start {seconds}s early", () => Child = new MainMenuCountdownLighting(DateTimeOffset.Now + TimeSpan.FromSeconds(seconds)));
        }
    }
}
