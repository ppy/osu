// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Colour;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Pooling;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Timing;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Screens.Play.HUD
{
    public partial class FlowKeyCounter : KeyCounter
    {
        /// <summary>
        /// Whether to display the trigger name.
        /// </summary>
        public BindableBool ShowTriggerName { get; } = new BindableBool(true);

        /// <summary>
        /// How long it takes an input to travel through the whole flow.
        /// </summary>
        public BindableDouble FlowDuration { get; } = new BindableDouble(500);

        public BindableColour4 AccentColour { get; } = new BindableColour4(Colour4.White);

        private readonly DrawablePool<FlowBar> barPool = new DrawablePool<FlowBar>(5);

        private Container flow = null!;
        private OsuSpriteText keyNameText = null!;
        private BufferedContainer mainContent = null!;

        private FlowBar? activeBar;

        [Resolved]
        private GameplayClockContainer? gameplayClock { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        private readonly StopwatchClock clock = new StopwatchClock();

        public FlowKeyCounter(InputTrigger trigger)
            : base(trigger)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            RelativeSizeAxes = Axes.Y;
            Width = ArgonKeyCounter.WIDTH;

            Children = new Drawable[]
            {
                barPool,
                mainContent = new BufferedContainer
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Bottom = 14 },
                    Children = new Drawable[]
                    {
                        flow = new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Clock = new FramedClock(clock),
                        },
                        new Box
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = 60,
                            Blending = new BlendingParameters
                            {
                                Source = BlendingType.Zero,
                                Destination = BlendingType.One,
                                SourceAlpha = BlendingType.Zero,
                                DestinationAlpha = BlendingType.OneMinusSrcAlpha
                            },
                            Colour = ColourInfo.GradientVertical(
                                Color4.White.Opacity(1f),
                                Color4.White.Opacity(0f)
                            ),
                        },
                        // This box ensures that this skinnable component does not look broken when rotated by a non-multiple of 90 degrees.
                        // The buffered container this is in is always axis-aligned, meaning that when rotation isn't a multiple of 90deg,
                        // there's a triangular region of the backing buffer that is technically out of the bounds of the drawable.
                        // The above gradiented box does not cover that region.
                        // Therefore, if this is removed, and the component is rotated, the triangle-shaped area beyond the bounds
                        // of the container will show a solid colour when any bar starts scrolling out of bounds.
                        // You could say that this should be fixed by enabling masking on the top-level container here,
                        // but that looks ugly because it leaves behind aliasing jaggies that even `MaskingSmoothness` cannot get rid of.
                        new Box
                        {
                            RelativeSizeAxes = Axes.X,
                            Height = ArgonKeyCounter.WIDTH,
                            Anchor = Anchor.TopLeft,
                            Origin = Anchor.BottomLeft,
                            Blending = new BlendingParameters
                            {
                                Source = BlendingType.Zero,
                                Destination = BlendingType.One,
                                SourceAlpha = BlendingType.Zero,
                                DestinationAlpha = BlendingType.Zero
                            }
                        }
                    },
                },
                new Container
                {
                    AutoSizeAxes = Axes.Both,
                    Anchor = Anchor.BottomCentre,
                    Origin = Anchor.BottomCentre,
                    Children = new Drawable[]
                    {
                        new UprightAspectMaintainingContainer
                        {
                            AutoSizeAxes = Axes.Both,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Child = keyNameText = new OsuSpriteText
                            {
                                Alpha = 0,
                                Anchor = Anchor.Centre,
                                Origin = Anchor.Centre,
                                Colour = colours.Blue0,
                                Text = Trigger.Name,
                                Font = OsuFont.Torus.With(size: ArgonKeyCounter.LABEL_FONT_SIZE, weight: FontWeight.Bold),
                            }
                        }
                    }
                },
            };
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            gameplayClock?.IsPaused.BindValueChanged(paused =>
            {
                if (paused.NewValue)
                    clock.Stop();
                else
                    clock.Start();
            }, true);

            AccentColour.BindValueChanged(col =>
            {
                mainContent.BackgroundColour = col.NewValue.MultiplyAlpha(0);
                mainContent.Colour = col.NewValue;
            }, true);

            ShowTriggerName.BindValueChanged(s =>
            {
                if (s.NewValue)
                {
                    keyNameText.FadeIn(200, Easing.OutQuint);
                    mainContent.TransformTo(nameof(Padding), new MarginPadding { Bottom = 14 }, 200, Easing.OutQuint);
                }
                else
                {
                    keyNameText.FadeOut(200, Easing.OutQuint);
                    mainContent.TransformTo(nameof(Padding), new MarginPadding { Bottom = 0 }, 200, Easing.OutQuint);
                }
            }, true);
        }

        protected override void Activate(bool forwardPlayback = true)
        {
            base.Activate(forwardPlayback);

            flow.Add(activeBar = barPool.Get(bar => bar.Colour = AccentColour.Value));

            activeBar.Begin(FlowDuration.Value);

            keyNameText.FadeColour(Colour4.White, 10, Easing.OutQuint);
        }

        protected override void Deactivate(bool forwardPlayback = true)
        {
            base.Deactivate(forwardPlayback);

            activeBar?.Release(FlowDuration.Value);
            activeBar = null;

            keyNameText.FadeColour(colours.Blue0, 200, Easing.OutQuart);
        }

        private partial class FlowBar : PoolableDrawable
        {
            public FlowBar()
            {
                RelativeSizeAxes = Axes.Both;
                RelativePositionAxes = Axes.Y;

                Anchor = Anchor.BottomCentre;
                Origin = Anchor.BottomCentre;

                CornerRadius = ArgonKeyCounter.LINE_HEIGHT / 2;
                Masking = true;

                InternalChild = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                };
            }

            public void Begin(double duration)
            {
                ClearTransforms(true);

                Position = Vector2.Zero;
                Height = 0;
                Alpha = 1;

                this.ResizeHeightTo(1, duration);
            }

            public void Release(double duration)
            {
                ClearTransforms(targetMember: nameof(Height));

                this.MoveToY(-1, duration)
                    // Matches fade of ArgonKeyCounter
                    .FadeTo(0.8f, 250, Easing.OutQuart)
                    .Expire();
            }
        }
    }
}
