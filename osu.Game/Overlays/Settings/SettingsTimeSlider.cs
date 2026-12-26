// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System.Numerics;
using osu.Framework.Graphics;
using osu.Game.Graphics.UserInterface;

namespace osu.Game.Overlays.Settings
{
    public partial class SettingsTimeSlider<TValue> : SettingsSlider<TValue>
        where TValue : struct, INumber<TValue>, IMinMaxValue<TValue>
    {
        protected override Drawable CreateControl() => new TimeSlider { RelativeSizeAxes = Axes.X };
    }
}
