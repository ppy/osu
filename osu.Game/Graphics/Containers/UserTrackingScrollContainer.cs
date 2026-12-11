// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Graphics;
using osuTK;

namespace osu.Game.Graphics.Containers
{
    public partial class UserTrackingScrollContainer : UserTrackingScrollContainer<Drawable>
    {
        public UserTrackingScrollContainer(Direction direction = Direction.Vertical)
            : base(direction)
        {
        }
    }

    public partial class UserTrackingScrollContainer<T> : OsuScrollContainer<T>
        where T : Drawable
    {
        /// <summary>
        /// Whether the last scroll event was user triggered, directly on the scroll container.
        /// </summary>
        public bool UserScrolling { get; private set; }

        public event Action<double>? UserScrolledByAmount;

        public UserTrackingScrollContainer(Direction direction = Direction.Vertical)
            : base(direction)
        {
        }

        protected override void OnUserScroll(double value, bool animated = true, double? distanceDecay = null)
        {
            UserScrolling = true;

            UserScrolledByAmount?.Invoke(Math.Abs(Target - value));
            base.OnUserScroll(value, animated, distanceDecay);
        }

        public new void ScrollIntoView(Drawable target, bool animated = true)
        {
            UserScrolling = false;
            base.ScrollIntoView(target, animated);
        }

        public new void ScrollTo(Drawable d, bool animated = true)
        {
            UserScrolling = false;
            base.ScrollTo(d, animated);
        }

        protected override void ScrollToAbsolutePosition(Vector2 screenSpacePosition)
        {
            UserScrolling = true;
            base.ScrollToAbsolutePosition(screenSpacePosition);
        }

        public new void ScrollTo(double value, bool animated = true, double? distanceDecay = null)
        {
            UserScrolling = false;
            base.ScrollTo(value, animated, distanceDecay);
        }

        public new void ScrollToEnd(bool animated = true, bool allowDuringDrag = false)
        {
            UserScrolling = false;
            base.ScrollToEnd(animated, allowDuringDrag);
        }
    }
}
