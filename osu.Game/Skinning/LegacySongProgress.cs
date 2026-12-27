// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using osu.Framework.Allocation;
using osu.Framework.Extensions.Color4Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Cursor;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.UserInterface;
using osu.Framework.Input.Events;
using osu.Framework.Localisation;
using osu.Framework.Threading;
using osu.Framework.Utils;
using osu.Game.Graphics;
using osu.Game.Screens.Play;
using osu.Game.Screens.Play.HUD;
using osuTK;
using osuTK.Graphics;

namespace osu.Game.Skinning
{
    public partial class LegacySongProgress : SongProgress, IHasTooltip
    {
        /// <summary>
        /// Action which is invoked when a seek is requested, with the proposed millisecond value for the seek operation.
        /// </summary>
        public Action<double>? OnSeek { get; set; }

        private Container progressContainer = null!;
        private CircularProgress audioProgress = null!;
        private CircularProgress playfieldProgress = null!;
        private bool handleClick;
        private ScheduledDelegate? scheduledSeek;
        private Vector2 lastMousePos;

        private readonly Color4 mainColour = new Color4(255, 255, 255, 153);

        private double length => LastHitTime - FirstHitTime;

        public LocalisableString TooltipText
        {
            get
            {
                if (!Interactive.Value)
                    return default;

                float relativeAngle = calculateRelativeAngle(lastMousePos);

                TimeSpan currentSpan = TimeSpan.FromMilliseconds(Math.Round(length * relativeAngle));

                int seconds = currentSpan.Duration().Seconds;
                int minutes = (int)Math.Floor(currentSpan.Duration().TotalMinutes);

                return $"{minutes}:{seconds:D2} ({relativeAngle:P0})";
            }
        }

        [Resolved]
        private Player? player { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        public LegacySongProgress()
        {
            // User shouldn't be able to adjust width/height of this as `CircularProgress` doesn't
            // handle stretched cases well.
            AutoSizeAxes = Axes.Both;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            InternalChildren = new Drawable[]
            {
                progressContainer = new Container
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    RelativeSizeAxes = Axes.Both,
                    Size = new Vector2(0.92f),
                    Children = new Drawable[]
                    {
                        audioProgress = new CircularProgress
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                        playfieldProgress = new CircularProgress
                        {
                            RelativeSizeAxes = Axes.Both,
                        },
                    }
                },
                new CircularContainer
                {
                    Size = new Vector2(33),
                    Masking = true,
                    BorderColour = Colour4.White,
                    BorderThickness = 2,
                    Child = new Box
                    {
                        RelativeSizeAxes = Axes.Both,
                        AlwaysPresent = true,
                        Alpha = 0,
                    }
                },
                new Circle
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Colour = Colour4.White,
                    Size = new Vector2(4),
                }
            };
        }

        protected override void UpdateProgress(double progress, bool isIntro)
        {
            double trackTime = length * progress;
            double audioTime = Math.Clamp(GameplayClock.CurrentTime - FirstHitTime, 0.0, length);

            if (trackTime > audioTime)
                progressContainer.ChangeChildDepth(audioProgress, -1);
            else
                progressContainer.ChangeChildDepth(audioProgress, 1);

            float timeDelta = (float)Math.Abs(audioTime - trackTime);

            const float colour_transition_threshold = 20000;

            audioProgress.Colour = Interpolation.ValueAt(
                Math.Min(timeDelta, colour_transition_threshold),
                mainColour.Opacity(0),
                colours.BlueDark.Opacity(0.6f),
                0, colour_transition_threshold,
                Easing.OutQuint);

            if (isIntro)
            {
                playfieldProgress.Scale = new Vector2(-1, 1);
                playfieldProgress.Anchor = Anchor.TopRight;
                playfieldProgress.Colour = new Colour4(199, 255, 47, 153);
                playfieldProgress.Progress = 1 - progress;

                audioProgress.Progress = 0;
            }
            else
            {
                playfieldProgress.Scale = new Vector2(1);
                playfieldProgress.Anchor = Anchor.TopLeft;
                playfieldProgress.Colour = mainColour;
                playfieldProgress.Progress = progress;

                audioProgress.Progress = (float)Interpolation.Lerp(audioProgress.Progress, length == 0 ? 1 : audioTime / length, Math.Clamp(Time.Elapsed / 40, 0, 1));
            }
        }

        protected override bool OnMouseMove(MouseMoveEvent e)
        {
            base.OnMouseMove(e);

            if (!IsDragged)
                lastMousePos = e.ScreenSpaceMousePosition;

            return false;
        }

        protected override bool OnMouseDown(MouseDownEvent e)
        {
            handleClick = true;
            return base.OnMouseDown(e);
        }

        protected override bool OnClick(ClickEvent e)
        {
            if (handleClick)
                handleMouseInput(e);

            return true;
        }

        protected override bool OnDragStart(DragStartEvent e)
        {
            handleClick = false;
            handleMouseInput(e);
            return true;
        }

        protected override void OnDrag(DragEvent e)
        {
            base.OnDrag(e);
            lastMousePos = e.ScreenSpaceMousePosition;
            handleMouseInput(e);
        }

        private void handleMouseInput(UIEvent e)
        {
            float relativeAngle = calculateRelativeAngle(e.ScreenSpaceMousePosition);

            scheduledSeek?.Cancel();
            scheduledSeek = Schedule(() =>
            {
                double seekTarget = FirstHitTime + length * relativeAngle;
                player?.Seek(seekTarget);
                OnSeek?.Invoke(seekTarget);
            });
        }

        private float calculateRelativeAngle(Vector2 screenSpaceMousePosition)
        {
            float xPos = ToLocalSpace(screenSpaceMousePosition).X - DrawWidth / 2;
            float yPos = ToLocalSpace(screenSpaceMousePosition).Y - DrawHeight / 2;

            float rad = MathF.Atan2(yPos, xPos) + MathF.PI / 2;
            if (rad < 0) rad += 2 * MathF.PI;
            float relativeAngle = rad / (2 * MathF.PI);

            return relativeAngle;
        }
    }
}
