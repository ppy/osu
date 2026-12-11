// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Threading;
using osu.Game.Graphics;
using osu.Game.Online.Chat;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Rooms;
using osu.Game.Overlays;
using Container = osu.Framework.Graphics.Containers.Container;

namespace osu.Game.Screens.OnlinePlay.Match.Components
{
    public partial class MatchChatDisplay : StandAloneChatDisplay
    {
        [Resolved]
        private ChannelManager? channelManager { get; set; }

        [Resolved]
        private MultiplayerClient? multiplayerClient { get; set; }

        [Resolved]
        private OverlayColourProvider? colourProvider { get; set; }

        [Resolved]
        private OsuColour colours { get; set; } = null!;

        private readonly Room room;
        private readonly bool leaveChannelOnDispose;

        private Box countdownBackground = null!;
        private TextFlowContainer countdownText = null!;
        private TournamentCountdown? countdown;
        private double countdownChangeTime;
        private ScheduledDelegate? countdownUpdateDelegate;

        public MatchChatDisplay(Room room, bool leaveChannelOnDispose = true)
            : base(true)
        {
            this.room = room;
            this.leaveChannelOnDispose = leaveChannelOnDispose;
        }

        [BackgroundDependencyLoader]
        private void load()
        {
            AddInternal(new Container
            {
                RelativeSizeAxes = Axes.X,
                AutoSizeAxes = Axes.Y,
                Depth = float.MinValue,
                Padding = new MarginPadding(3),
                Child = new Container
                {
                    RelativeSizeAxes = Axes.X,
                    AutoSizeAxes = Axes.Y,
                    AutoSizeEasing = Easing.Out,
                    AutoSizeDuration = 300,
                    Masking = true,
                    CornerRadius = 7,
                    Children = new Drawable[]
                    {
                        countdownBackground = new Box
                        {
                            RelativeSizeAxes = Axes.Both,
                            Colour = colourProvider?.Background3 ?? colours.Gray4,
                        },
                        countdownText = new TextFlowContainer(t => t.Font = OsuFont.Style.Caption1.With(weight: FontWeight.SemiBold))
                        {
                            RelativeSizeAxes = Axes.X,
                            AutoSizeAxes = Axes.Y,
                            BypassAutoSizeAxes = Axes.Y,
                            Padding = new MarginPadding(8),
                        },
                    }
                }
            });
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            room.PropertyChanged += onRoomPropertyChanged;

            if (multiplayerClient != null)
            {
                multiplayerClient.RoomUpdated += onRoomUpdated;
                onRoomUpdated();
            }

            updateChannel();
        }

        private void onRoomPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(Room.ChannelId))
                updateChannel();
        }

        private void updateChannel()
        {
            if (room.RoomID == null || room.ChannelId == 0)
                return;

            Channel.Value = channelManager?.JoinChannel(new Channel { Id = room.ChannelId, Type = ChannelType.Multiplayer, Name = $"#lazermp_{room.RoomID.Value}" });
        }

        private void onRoomUpdated()
        {
            Debug.Assert(multiplayerClient != null);

            var newCountdown = multiplayerClient.Room?.ActiveCountdowns.OfType<TournamentCountdown>().SingleOrDefault();

            if (newCountdown != countdown)
            {
                countdown = newCountdown;
                // importantly, this write must NOT be scheduled.
                // this ensures that countdowns elapse correctly even when this component's instance isn't actively updating.
                countdownChangeTime = Time.Current;
            }

            Scheduler.AddOnce(onCountdownTick);
        }

        private TimeSpan countdownTimeRemaining
        {
            get
            {
                Debug.Assert(countdown != null);

                double timeElapsed = Time.Current - countdownChangeTime;
                TimeSpan remaining;

                if (timeElapsed > countdown.TimeRemaining.TotalMilliseconds)
                    remaining = TimeSpan.Zero;
                else
                    remaining = countdown.TimeRemaining - TimeSpan.FromMilliseconds(timeElapsed);

                return remaining;
            }
        }

        private void scheduleNextCountdownUpdate()
        {
            countdownUpdateDelegate?.Cancel();

            if (countdown != null)
            {
                // The remaining time on a countdown may be at a fractional portion between two seconds.
                // We want to align certain audio/visual cues to the point at which integer seconds change.
                // To do so, we schedule to the next whole second. Note that scheduler invocation isn't
                // guaranteed to be accurate, so this may still occur slightly late, but even in such a case
                // the next invocation will be roughly correct.
                double timeToNextSecond = countdownTimeRemaining.TotalMilliseconds % 1000;

                countdownUpdateDelegate = Scheduler.AddDelayed(onCountdownTick, timeToNextSecond);
            }
            else
            {
                countdownUpdateDelegate?.Cancel();
                countdownUpdateDelegate = null;
            }
        }

        private void onCountdownTick()
        {
            if (countdown == null)
            {
                countdownText.BypassAutoSizeAxes = Axes.Y;
                return;
            }

            countdownText.BypassAutoSizeAxes = Axes.None;

            int secondsRemaining = (int)countdownTimeRemaining.TotalSeconds;

            if (secondsRemaining > 0)
            {
                countdownText.Text = $@"{countdown.Reason ?? "Countdown"} ends in {secondsRemaining} seconds.";

                if (secondsRemaining > 30)
                    countdownText.Colour = colourProvider?.Content1 ?? Colour4.White;
                else if (secondsRemaining > 5)
                    countdownText.Colour = colours.Orange1;
                else
                    countdownText.Colour = colours.Red0;

                if (secondsRemaining % 60 == 0 || secondsRemaining == 30 || secondsRemaining == 10 || secondsRemaining <= 5)
                    countdownBackground.FlashColour(colourProvider?.Background1 ?? colours.Gray7, 1000, Easing.OutSine);

                scheduleNextCountdownUpdate();
            }
            else
            {
                countdownText.Text = $@"{countdown.Reason ?? "Countdown"} has ended.";
                countdownUpdateDelegate = Scheduler.AddDelayed(() => countdownText.BypassAutoSizeAxes = Axes.Y, 5000);
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);

            room.PropertyChanged -= onRoomPropertyChanged;

            if (multiplayerClient != null)
                multiplayerClient.RoomUpdated -= onRoomUpdated;

            if (leaveChannelOnDispose)
                channelManager?.LeaveChannel(Channel.Value);
        }
    }
}
