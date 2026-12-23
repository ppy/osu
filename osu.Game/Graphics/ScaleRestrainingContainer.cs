// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Game.Graphics.Containers;
using osu.Game.Screens;
using osuTK;

namespace osu.Game.Graphics
{
    /// <summary>
    /// The game window scales via two main scale components:
    /// - UI Scale, adjusted by user via settings
    /// - <see cref="IScalingContainerDrawSizeSource"/>, adjusted per platform to make objects bigger on screen on smaller devices.
    ///   This one is a bit confusing to understand, but basically, adjusting the height downwards from the default 768 px will result in
    ///   larger UI elements as the game adjusts to the new frame of reference.
    ///
    /// This container allows undoing any non-standard scale to ensure content is rendered the same relative size
    /// (relative to the game window) across all platforms.
    /// </summary>
    public partial class ScaleRestrainingContainer : ScalingContainer.ScalingDrawSizePreservingFillContainer
    {
        /// <summary>
        /// An optional minimum scale for content compared to 100% at 1024x768.
        ///
        /// Defaults to 1.0 (no scale changes are allowed).
        /// </summary>
        public float? MinScale { get; init; } = 1;

        /// <summary>
        /// An optional maximum scale for content compared to 100% at 1024x768.
        ///
        /// Defaults to 1.0 (no scale changes are allowed).
        /// </summary>
        public float? MaxScale { get; init; } = 1;

        [Resolved(canBeNull: true)]
        private IScalingContainerDrawSizeSource? drawSizeSource { get; set; }

        public ScaleRestrainingContainer(bool unapplyUIScale = true)
            : base(unapplyUIScale)
        {
        }

        protected override void Update()
        {
            float drawSizeScale = 1;

            if (drawSizeSource != null)
            {
                float baseAspectRatio = OsuGame.DEFAULT_TARGET_DRAW_SIZE.X / OsuGame.DEFAULT_TARGET_DRAW_SIZE.Y;

                // See remarks in xmldoc for explanation when this quantity is different than `base_aspect_ratio`.
                Vector2 targetSize = drawSizeSource.ScalingContainerTargetDrawSize;
                float aspectRatio = targetSize.X / targetSize.Y;

                // Calculate the net scaling of the game contents from per-platform adjustments of `targetDrawSize`
                // from the baseline aspect ratio.
                drawSizeScale = aspectRatio / baseAspectRatio;
            }

            // First undo both scales (DrawSize spec and user UI scale)
            float scaleUndo = CurrentScale * drawSizeScale;
            // Then reapply a limited scale bounds per container spec.
            float scaleReapply = Math.Clamp(scaleUndo, MinScale ?? 0, MaxScale ?? float.MaxValue);

            float clampRatio = scaleReapply / scaleUndo;
            Size = new Vector2(1f / clampRatio);
            Scale = new Vector2(clampRatio);
        }
    }
}
