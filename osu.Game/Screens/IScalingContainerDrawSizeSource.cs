// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osuTK;

namespace osu.Game.Screens
{
    /// <summary>
    /// Some platforms want to override the default draw size of the game (1024x768).
    ///
    /// This is the easiest way to size the game at a global level for platforms like mobile, where we want things to be
    /// much bigger on screen.
    /// </summary>
    [Cached]
    public interface IScalingContainerDrawSizeSource
    {
        /// <summary>
        /// The target draw size.
        /// </summary>
        Vector2 ScalingContainerTargetDrawSize { get; }
    }
}
