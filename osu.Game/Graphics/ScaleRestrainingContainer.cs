// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Game.Graphics.Containers;
using osu.Game.Screens;
using osuTK;

namespace osu.Game.Graphics
{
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

        public ScaleRestrainingContainer()
            : base(true)
        {
        }

        protected override void Update()
        {
            float drawSizeScale = 1;

            if (drawSizeSource != null)
            {
                const float base_aspect_ratio = 1024f / 768f;

                Vector2 targetSize = drawSizeSource.ScalingContainerTargetDrawSize;
                float aspectRatio = targetSize.X / targetSize.Y;

                drawSizeScale = 1 / Math.Min(1, base_aspect_ratio / aspectRatio);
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
