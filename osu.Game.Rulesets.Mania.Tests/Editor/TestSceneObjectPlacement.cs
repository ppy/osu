// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Testing;
using osu.Game.Configuration;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.UI;
using osu.Game.Tests.Visual;
using osuTK.Input;

namespace osu.Game.Rulesets.Mania.Tests.Editor
{
    public partial class TestSceneObjectPlacement : EditorTestScene
    {
        protected override Ruleset CreateEditorRuleset() => new ManiaRuleset();

        [Resolved]
        private OsuConfigManager config { get; set; } = null!;

        [Test]
        public void TestPlacementBeforeTrackStart()
        {
            AddStep("Seek to 0", () => EditorClock.Seek(0));
            AddStep("Select note", () => InputManager.Key(Key.Number2));
            placeObject();

            allNotesValidTime();
        }

        [Test]
        public void TestHoldPlacementBeforeTrackStart()
        {
            AddStep("Seek to 0", () => EditorClock.Seek(0));

            placeObject();

            AddStep("Select hold", () => InputManager.Key(Key.Number3));

            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("begin placement", () => InputManager.PressButton(MouseButton.Left));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.TopLeft));
            AddStep("end placement", () => InputManager.ReleaseButton(MouseButton.Left));

            allNotesValidTime();
        }

        [Test]
        public void TestHoldWithNoDurationNotePlacementBeforeTrackStart()
        {
            AddStep("Seek to 0", () => EditorClock.Seek(0));

            placeObject();

            AddStep("Select hold", () => InputManager.Key(Key.Number3));

            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("begin placement", () => InputManager.PressButton(MouseButton.Left));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("end placement", () => InputManager.ReleaseButton(MouseButton.Left));

            allNotesValidTime();
        }

        [Test]
        public void TestSeekOnNotePlacement()
        {
            double? initialTime = null;

            AddStep("store initial time", () => initialTime = EditorClock.CurrentTime);
            AddStep("change seek setting to true", () => config.SetValue(OsuSetting.EditorAutoSeekOnPlacement, true));
            placeObject();
            AddUntilStep("wait for seek to complete", () => !EditorClock.IsSeeking);
            AddAssert("seeked forward to object", () => EditorClock.CurrentTime, () => Is.GreaterThan(initialTime!));
        }

        [Test]
        public void TestNoSeekOnNotePlacement()
        {
            double? initialTime = null;

            AddStep("store initial time", () => initialTime = EditorClock.CurrentTime);
            AddStep("change seek setting to false", () => config.SetValue(OsuSetting.EditorAutoSeekOnPlacement, false));
            placeObject();
            AddAssert("not seeking", () => !EditorClock.IsSeeking);
            AddAssert("time is unchanged", () => EditorClock.CurrentTime, () => Is.EqualTo(initialTime));
        }

        [Test]
        public void TestNoTwoObjectsAtSameTimeAndColumn()
        {
            AddStep("change seek setting to false", () => config.SetValue(OsuSetting.EditorAutoSeekOnPlacement, false));
            emptyBeatmap();

            AddStep("select note placement tool", () => InputManager.Key(Key.Number2));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("place note", () => InputManager.Click(MouseButton.Left));
            AddAssert("beatmap has 1 object", () => EditorBeatmap.HitObjects, () => Has.Count.EqualTo(1));

            AddStep("select note placement tool", () => InputManager.Key(Key.Number2));
            AddStep("move mouse to centre of first column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().First().ScreenSpaceDrawQuad.Centre));
            AddStep("place note", () => InputManager.Click(MouseButton.Left));
            AddAssert("beatmap has 2 objects", () => EditorBeatmap.HitObjects, () => Has.Count.EqualTo(2));

            AddStep("select note placement tool", () => InputManager.Key(Key.Number2));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("place note", () => InputManager.Click(MouseButton.Left));
            AddAssert("beatmap has 2 objects", () => EditorBeatmap.HitObjects, () => Has.Count.EqualTo(2));
        }

        [Test]
        public void TestHoldPlacement()
        {
            emptyBeatmap();

            AddStep("Seek to 4000", () => EditorClock.Seek(4000));
            AddStep("Select hold", () => InputManager.Key(Key.Number3));

            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("begin placement", () => InputManager.PressButton(MouseButton.Left));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.TopLeft));
            AddStep("end placement", () => InputManager.ReleaseButton(MouseButton.Left));

            AddAssert("beatmap has one hold", () => EditorBeatmap.HitObjects.OfType<HoldNote>(), () => Has.One.Items);
        }

        [Test]
        public void TestHoldWithNoDurationNotePlacement()
        {
            emptyBeatmap();

            AddStep("Seek to 4000", () => EditorClock.Seek(4000));
            AddStep("Select hold", () => InputManager.Key(Key.Number3));

            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("place note", () => InputManager.Click(MouseButton.Left));

            AddAssert("beatmap has one note", () => EditorBeatmap.HitObjects.OfType<Note>(), () => Has.One.Items);
        }

        private void allNotesValidTime()
        {
            AddAssert("No notes placed", () =>
            {
                double minimumValidTime = EditorBeatmap.ControlPointInfo.TimingPoints.First().Time;
                return EditorBeatmap.HitObjects.All(x => x.StartTime >= minimumValidTime);
            });
        }

        private void emptyBeatmap()
        {
            AddStep("clear beatmap", () => EditorBeatmap.Clear());
        }

        private void placeObject()
        {
            AddStep("select note placement tool", () => InputManager.Key(Key.Number2));
            AddStep("move mouse to centre of last column", () => InputManager.MoveMouseTo(this.ChildrenOfType<Column>().Last().ScreenSpaceDrawQuad.Centre));
            AddStep("place note", () => InputManager.Click(MouseButton.Left));
        }
    }
}
