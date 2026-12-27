// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Game.Graphics.Containers;
using osuTK;

namespace osu.Game.Screens
{
    /// <remarks>
    /// <para>
    /// Mobile platforms override the default draw size of the game (1024x768).
    /// </para>
    /// <para>
    /// The screens of modern mobile devices usually have a widescreen form factor, with aspect ratios well above 16:9.
    /// If the default draw size of the game is 1024x768 (which is an aspect ratio of 4:3), the game contents have
    /// to be significantly shrunken down to fit height-wise into such a wide screen.
    /// </para>
    /// <para>
    /// Therefore, mobile devices are allowed to adjust the height component of this 1024x768 default
    /// such that the resulting target draw size matches their aspect ratio exactly.
    /// In turn, this means that the shrinking-down effect of
    /// <see cref="ScalingContainer.ScalingDrawSizePreservingFillContainer"/>
    /// is essentially gone, and thus causing a net increase in scale of the game UI.
    /// </para>
    /// <para>
    /// Adjusting scale this way still respect aspect ratio, making it scale quite amicably to tablet sized devices as well.
    /// </para>
    /// </remarks>
    [Cached]
    public interface IScalingContainerDrawSizeSource
    {
        /// <summary>
        /// The target draw size.
        /// </summary>
        /// <inheritdoc cref="IScalingContainerDrawSizeSource" />
        Vector2 ScalingContainerTargetDrawSize { get; }
    }
}
