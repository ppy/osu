// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Threading;
using osu.Game.Online.Chat;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Rooms;

namespace osu.Game.Screens.OnlinePlay.Match.Components
{
    public partial class MatchChatDisplay : StandAloneChatDisplay
    {
        [Resolved]
        private ChannelManager? channelManager { get; set; }

        [Resolved]
        private MultiplayerClient? multiplayerClient { get; set; }

        private readonly Room room;
        private readonly bool leaveChannelOnDispose;

        private TournamentCountdown? countdown;
        private double countdownChangeTime;
        private ScheduledDelegate? countdownUpdateDelegate;

        public MatchChatDisplay(Room room, bool leaveChannelOnDispose = true)
            : base(true)
        {
            this.room = room;
            this.leaveChannelOnDispose = leaveChannelOnDispose;
        }

        protected override void LoadComplete()
        {
            base.LoadComplete();

            room.PropertyChanged += onRoomPropertyChanged;

            if (multiplayerClient != null)
                multiplayerClient.RoomUpdated += onRoomUpdated;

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

        private void onRoomUpdated() => Scheduler.AddOnce(() =>
        {
            Debug.Assert(multiplayerClient?.Room != null);

            var newCountdown = multiplayerClient.Room.ActiveCountdowns.OfType<TournamentCountdown>().SingleOrDefault();

            if (newCountdown != countdown)
            {
                countdown = newCountdown;
                countdownChangeTime = Time.Current;
            }

            scheduleNextCountdownUpdate();
        });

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

            void onCountdownTick()
            {
                if (Channel.Value == null)
                    return;

                int secondsRemaining = (int)countdownTimeRemaining.TotalSeconds;

                if (secondsRemaining > 0 && (secondsRemaining % 60 == 0 || secondsRemaining == 30 || secondsRemaining == 10 || secondsRemaining <= 5))
                    Channel.Value.AddNewMessages(new InfoMessage($@"{countdown.Reason ?? "Countdown"} ends in {secondsRemaining} seconds."));

                if (secondsRemaining == 0)
                    Channel.Value.AddNewMessages(new InfoMessage($@"{countdown.Reason ?? "Countdown"} has ended."));

                if (secondsRemaining > 0)
                    scheduleNextCountdownUpdate();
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
