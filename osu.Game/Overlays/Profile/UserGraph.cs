// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Game.Graphics;
using osu.Game.Graphics.Sprites;
using osu.Game.Graphics.UserInterface;
using osuTK;

namespace osu.Game.Overlays.Profile
{
    /// <summary>
    /// Graph which is used in <see cref="UserProfileOverlay"/> to present changes in user statistics over time.
    /// </summary>
    /// <typeparam name="TKey">Type of data to be used for X-axis of the graph.</typeparam>
    /// <typeparam name="TValue">Type of data to be used for Y-axis of the graph.</typeparam>
    public abstract partial class UserGraph<TKey, TValue> : Container, IHasCustomTooltip<UserGraphTooltipContent?>
    {
        protected const float FADE_DURATION = 150;

        /// <summary>
        /// Applies a padding only to the graph displayed by this component.
        /// </summary>
        /// <remarks>
        /// This should be used instead of applying padding directly to the
        /// root drawable, since doing that would cause the <see cref="Placeholder"/>
        /// to be positioned off-centre.
        /// </remarks>
        public MarginPadding GraphPadding
        {
            get => container.Padding;
            init => container.Padding = value;
        }

        public LocalisableString Placeholder
        {
            get => placeholder.Text;
            init => placeholder.Text = value;
        }

        private readonly Container container;
        private readonly UserLineGraph graph;
        private readonly OsuSpriteText placeholder;
        private KeyValuePair<TKey, TValue>[]? data;
        private int hoveredIndex = -1;

        protected UserGraph()
        {
            AddRange(new Drawable[]
            {
                container = new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        graph = new UserLineGraph
                        {
                            RelativeSizeAxes = Axes.Both,
                            Alpha = 0
                        },
                    },
                },
                placeholder = new OsuSpriteText
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Font = OsuFont.GetFont(size: 12, weight: FontWeight.Regular)
                }
            });

            graph.OnBallMove += i => hoveredIndex = i;
        }

        [BackgroundDependencyLoader]
        private void load(OsuColour colours)
        {
            graph.LineColour = colours.Yellow;
        }

        private float lastHoverPosition;

        protected override bool OnHover(HoverEvent e)
        {
            if (data?.Length > 1)
            {
                graph.UpdateBallPosition(lastHoverPosition = e.MousePosition.X);
                graph.ShowBar();

                return true;
            }

            return base.OnHover(e);
        }

        protected override bool OnMouseMove(MouseMoveEvent e)
        {
            if (data?.Length > 1)
                graph.UpdateBallPosition(e.MousePosition.X);

            return base.OnMouseMove(e);
        }

        protected override void OnHoverLost(HoverLostEvent e)
        {
            graph.HideBar();
            base.OnHoverLost(e);
        }

        /// <summary>
        /// Set of values which will be used to create a graph.
        /// </summary>
        protected KeyValuePair<TKey, TValue>[]? Data
        {
            set
            {
                data = value;
                redrawGraph();
            }
        }

        private void redrawGraph()
        {
            hoveredIndex = -1;

            if (data?.Length > 1)
            {
                graph.Points = data.Select(p => new KeyValuePair<float, float>(GetDataPointX(p.Key), GetDataPointY(p.Value))).ToArray();
                ShowGraph();

                if (IsHovered)
                    graph.UpdateBallPosition(lastHoverPosition);
                return;
            }

            HideGraph();
        }

        /// <summary>
        /// Function used to convert the X value of a <see cref="Data"/> point to its actual
        /// X-axis position on the graph.
        /// </summary>
        /// <param name="value">Value to convert.</param>
        protected abstract float GetDataPointX(TKey value);

        /// <summary>
        /// Function used to convert the Y value of a <see cref="Data"/> point to its actual
        /// Y-axis position on the graph.
        /// </summary>
        /// <param name="value">Value to convert.</param>
        protected abstract float GetDataPointY(TValue value);

        protected virtual void ShowGraph()
        {
            graph.FadeIn(FADE_DURATION, Easing.Out);
            placeholder.FadeOut(FADE_DURATION, Easing.Out);
        }

        protected virtual void HideGraph()
        {
            graph.FadeOut(FADE_DURATION, Easing.Out);
            placeholder.FadeIn(FADE_DURATION, Easing.Out);
        }

        public ITooltip<UserGraphTooltipContent?> GetCustomTooltip() => new UserGraphTooltip();

        public UserGraphTooltipContent? TooltipContent
        {
            get
            {
                if (data == null || hoveredIndex == -1)
                    return null;

                var (key, value) = data[hoveredIndex];
                return GetTooltipContent(key, value);
            }
        }

        protected abstract UserGraphTooltipContent GetTooltipContent(TKey key, TValue value);

        protected partial class UserLineGraph : LineGraph
        {
            private readonly CircularContainer movingBall;
            private readonly Container bar;
            private readonly Box ballBg;
            private readonly Box line;

            public Action<int>? OnBallMove;

            public UserLineGraph()
            {
                Add(bar = new Container
                {
                    Origin = Anchor.TopCentre,
                    RelativeSizeAxes = Axes.Y,
                    AutoSizeAxes = Axes.X,
                    Alpha = 0,
                    RelativePositionAxes = Axes.Both,
                    Children = new Drawable[]
                    {
                        line = new Box
                        {
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            RelativeSizeAxes = Axes.Y,
                            Width = 2,
                        },
                        movingBall = new CircularContainer
                        {
                            Anchor = Anchor.TopCentre,
                            Origin = Anchor.Centre,
                            Size = new Vector2(20),
                            Masking = true,
                            BorderThickness = 4,
                            RelativePositionAxes = Axes.Y,
                            Child = ballBg = new Box { RelativeSizeAxes = Axes.Both }
                        }
                    }
                });
            }

            [BackgroundDependencyLoader]
            private void load(OverlayColourProvider colourProvider, OsuColour colours)
            {
                ballBg.Colour = colourProvider.Background5;
                movingBall.BorderColour = line.Colour = colours.Yellow;
            }

            public void UpdateBallPosition(float mouseXPosition)
            {
                const int duration = 200;
                int index = calculateIndex(mouseXPosition);
                Vector2 position = calculateBallPosition(index);
                movingBall.MoveToY(position.Y, duration, Easing.OutQuint);
                bar.MoveToX(position.X, duration, Easing.OutQuint);
                OnBallMove?.Invoke(index);
            }

            public void ShowBar() => bar.FadeIn(FADE_DURATION);

            public void HideBar() => bar.FadeOut(FADE_DURATION);

            private int calculateIndex(float mouseXPosition)
            {
                // Adapted from https://github.com/ppy/osu-web/blob/1fc73b8e857e1dba69c10fbf2648960165dd474d/resources/js/charts/line-chart.ts#L269.

                if (Points == null || Points.Length < 2)
                    return 0;

                // Convert mouse X position inside drawable to points array index, so it can be
                // binary searched. This is effectively the inverse of `GetXPosition`.
                float positionRelative = mouseXPosition / DrawWidth;
                float position = Points[0].Key + positionRelative * (Points[^1].Key - Points[0].Key);

                int search = Points.BinarySearch(new KeyValuePair<float, float>(position, 0), new PointComparer());

                if (search >= 0)
                    return search;

                int index = Math.Clamp(~search, 1, Points.Length - 1);

                if (position - Points[index - 1].Key <= Points[index].Key - position)
                    return index - 1;

                return index;
            }

            private Vector2 calculateBallPosition(int index)
            {
                if (Points == null)
                    return Vector2.Zero;

                float x = GetXPosition(Points[index].Key);
                float y = GetYPosition(Points[index].Value);
                return new Vector2(x, y);
            }

            // This is clunky, but there seems to be no other way to tell the builtin
            // binary search implementation to compare by a specific property.
            private class PointComparer : IComparer<KeyValuePair<float, float>>
            {
                public int Compare(KeyValuePair<float, float> x, KeyValuePair<float, float> y) => x.Key.CompareTo(y.Key);
            }
        }

        private partial class UserGraphTooltip : VisibilityContainer, ITooltip<UserGraphTooltipContent?>
        {
            protected readonly OsuSpriteText Label, Counter, BottomText;
            private readonly Box background;

            public UserGraphTooltip()
            {
                AutoSizeAxes = Axes.Both;
                Masking = true;
                CornerRadius = 10;

                Children = new Drawable[]
                {
                    background = new Box
                    {
                        RelativeSizeAxes = Axes.Both
                    },
                    new FillFlowContainer
                    {
                        AutoSizeAxes = Axes.Both,
                        Direction = FillDirection.Vertical,
                        Padding = new MarginPadding(10),
                        Children = new Drawable[]
                        {
                            new FillFlowContainer
                            {
                                AutoSizeAxes = Axes.Both,
                                Direction = FillDirection.Horizontal,
                                Spacing = new Vector2(3, 0),
                                Children = new Drawable[]
                                {
                                    Label = new OsuSpriteText
                                    {
                                        Font = OsuFont.GetFont(size: 12, weight: FontWeight.Bold),
                                    },
                                    Counter = new OsuSpriteText
                                    {
                                        Font = OsuFont.GetFont(size: 12, weight: FontWeight.Regular),
                                        Anchor = Anchor.BottomLeft,
                                        Origin = Anchor.BottomLeft,
                                    }
                                }
                            },
                            BottomText = new OsuSpriteText
                            {
                                Font = OsuFont.GetFont(size: 12, weight: FontWeight.Regular),
                            }
                        }
                    }
                };
            }

            [BackgroundDependencyLoader]
            private void load(OsuColour colours)
            {
                // Temporary colour since it's currently impossible to change it without bugs (see https://github.com/ppy/osu-framework/issues/3231)
                // If above is fixed, this should use OverlayColourProvider
                background.Colour = colours.Gray1;
            }

            public void SetContent(UserGraphTooltipContent? content)
            {
                if (content == null)
                    return;

                Label.Text = content.Name;
                Counter.Text = content.Count;
                BottomText.Text = content.Time;
            }

            private bool instantMove = true;

            public void Move(Vector2 pos)
            {
                if (instantMove)
                {
                    Position = pos;
                    instantMove = false;
                }
                else
                    this.MoveTo(pos, 200, Easing.OutQuint);
            }

            protected override void PopIn()
            {
                instantMove |= !IsPresent;
                this.FadeIn(200, Easing.OutQuint);
            }

            protected override void PopOut() => this.FadeOut(200, Easing.OutQuint);
        }
    }

    public class UserGraphTooltipContent
    {
        public LocalisableString Name { get; init; }
        public LocalisableString Count { get; init; }
        public LocalisableString Time { get; init; }
    }
}
