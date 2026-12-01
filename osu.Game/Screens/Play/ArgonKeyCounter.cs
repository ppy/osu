// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Game.Graphics;
using osu.Game.Graphics.Containers;
using osu.Game.Graphics.Sprites;
using osu.Game.Screens.Play.HUD;

namespace osu.Game.Screens.Play
{
    public partial class ArgonKeyCounter : KeyCounter
    {
        private Circle inputIndicator = null!;
        private OsuSpriteText keyNameText = null!;
        private OsuSpriteText countText = null!;

        private UprightAspectMaintainingContainer uprightContainer = null!;

        // These values were taken from Figma
        public const float LINE_HEIGHT = 4.5f;
        public const float LABEL_FONT_SIZE = 15;
        private const float count_font_size = 21;

        // Values from Figma didn't match visually
        // So these were just eyeballed
        public const float WIDTH = 52.5f;
        public const float HEIGHT = 45;

        private const float indicator_press_offset = 4;

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        public ArgonKeyCounter(InputTrigger trigger)
            : base(trigger)
        {
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            Children = new Drawable[]
            {
                inputIndicator = new Circle
                {
                    RelativeSizeAxes = Axes.X,
                    Height = LINE_HEIGHT,
                    Alpha = 0.5f
                },
                new Container
                {
                    RelativeSizeAxes = Axes.Both,
                    Padding = new MarginPadding { Top = LINE_HEIGHT + indicator_press_offset },
                    Children = new Drawable[]
                    {
                        uprightContainer = new UprightAspectMaintainingContainer
                        {
                            RelativeSizeAxes = Axes.Both,
                            Anchor = Anchor.Centre,
                            Origin = Anchor.Centre,
                            Children = new Drawable[]
                            {
                                keyNameText = new OsuSpriteText
                                {
                                    Anchor = Anchor.TopLeft,
                                    Origin = Anchor.TopLeft,
                                    Font = OsuFont.Torus.With(size: LABEL_FONT_SIZE, weight: FontWeight.Bold),
                                    Colour = colours.Blue0,
                                    Text = Trigger.Name
                                },
                                countText = new OsuSpriteText
                                {
                                    Anchor = Anchor.BottomLeft,
                                    Origin = Anchor.BottomLeft,
                                    Font = OsuFont.Torus.With(size: count_font_size, weight: FontWeight.Bold),
                                },
                            }
                        }
                    }
                },
            };

            Width = WIDTH;
            Height = HEIGHT;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            CountPresses.BindValueChanged(e => countText.Text = e.NewValue.ToString(@"#,0"), true);
        }

        protected override void Update()
        {
            base.Update();

            const float allowance = 6;
            float absRotation = Math.Abs(uprightContainer.Rotation) % 180;
            bool isRotated = absRotation > allowance && absRotation < (180 - allowance);

            keyNameText.Anchor =
                keyNameText.Origin = isRotated ? Anchor.TopCentre : Anchor.TopLeft;

            countText.Anchor =
                countText.Origin = isRotated ? Anchor.BottomCentre : Anchor.BottomLeft;
        }

        protected override void Activate(bool forwardPlayback = true)
        {
            base.Activate(forwardPlayback);

            keyNameText
                .FadeColour(Colour4.White, 10, Easing.OutQuint);

            inputIndicator
                .FadeIn(10, Easing.OutQuint)
                .MoveToY(0)
                .Then()
                .MoveToY(indicator_press_offset, 60, Easing.OutQuint);
        }

        protected override void Deactivate(bool forwardPlayback = true)
        {
            base.Deactivate(forwardPlayback);

            keyNameText
                .FadeColour(colours.Blue0, 200, Easing.OutQuart);

            inputIndicator
                .MoveToY(0, 250, Easing.OutQuart)
                .FadeTo(0.5f, 250, Easing.OutQuart);
        }
    }
}
