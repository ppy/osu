// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using NUnit.Framework;
using osu.Framework.Allocation;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Testing;
using osu.Game.Graphics.Cursor;
using osu.Game.Online.API;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Online.Chat;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Rooms;
using osu.Game.Overlays;
using osu.Game.Overlays.Chat;
using osu.Game.Screens.OnlinePlay.Match.Components;
using osuTK;

namespace osu.Game.Tests.Visual.Multiplayer
{
    public partial class TestSceneMatchChatDisplay : MultiplayerTestScene
    {
        private readonly APIUser admin = new APIUser
        {
            Username = "HappyStick",
            Id = 2,
            Colour = "f2ca34"
        };

        private readonly APIUser firstUser = new APIUser
        {
            Username = "BanchoBot",
            Id = 3,
        };

        private readonly APIUser secondUser = new APIUser
        {
            Username = "Zallius",
            Id = 4,
        };

        private readonly APIUser longUsernameUser = new APIUser
        {
            Username = "Very Long Long Username",
            Id = 5,
        };

        private ChannelManager channelManager = null!;
        private DialogOverlay dialogOverlay = null!;

        private Container content = null!;

        private TestMatchChatDisplay chatDisplay = null!;
        private int messageIdSequence;

        private Channel testChannel = null!;

        protected override Container<Drawable> Content => content;

        protected override IReadOnlyDependencyContainer CreateChildDependencies(IReadOnlyDependencyContainer parent)
        {
            var dependencies = new DependencyContainer(base.CreateChildDependencies(parent));
            var api = dependencies.Get<IAPIProvider>();

            base.Content.AddRange([
                channelManager = new ChannelManager(api),
                content = new OsuContextMenuContainer
                {
                    RelativeSizeAxes = Axes.Both,
                },
                dialogOverlay = new DialogOverlay(),
            ]);

            dependencies.Cache(channelManager);
            dependencies.CacheAs<IDialogOverlay>(dialogOverlay);

            return dependencies;
        }

        [SetUpSteps]
        public override void SetUpSteps()
        {
            base.SetUpSteps();

            AddStep("reset channel", () => channelManager.CurrentChannel.Value = null);
            AddStep("join room", () =>
            {
                var room = CreateDefaultRoom();
                room.ChannelId = 1234;
                JoinRoom(room);
            });
            AddUntilStep("wait for room", () => MultiplayerClient.ClientAPIRoom, () => Is.Not.Null);
            AddStep("reset chat displays", () => Schedule(() =>
            {
                messageIdSequence = 0;

                reinitialiseDrawableDisplay();
            }));
            AddUntilStep("wait for channel join", () => testChannel = channelManager.CurrentChannel.Value, () => Is.Not.Null);
        }

        private void reinitialiseDrawableDisplay()
        {
            Children = new Drawable[]
            {
                chatDisplay = new TestMatchChatDisplay(MultiplayerClient.ClientAPIRoom!)
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                    Margin = new MarginPadding(20),
                    Size = new Vector2(400, 200),
                },
            };
        }

        [Test]
        public void TestManyMessages()
        {
            sendRegularMessages();
            checkScrolledToBottom();

            AddStep("start countdown", () =>
            {
                MultiplayerClient.StartCountdown(new TournamentCountdown
                {
                    TimeRemaining = TimeSpan.FromSeconds(60)
                }).WaitSafely();
            });

            const int messages_per_call = 3;
            AddRepeatStep("add many messages", () =>
            {
                for (int i = 0; i < messages_per_call; i++)
                {
                    testChannel.AddNewMessages(new Message(messageIdSequence++)
                    {
                        Sender = longUsernameUser,
                        Content = "Many messages! " + Guid.NewGuid(),
                        Timestamp = DateTimeOffset.Now
                    });
                }
            }, 40);

            AddAssert("Ensure no adjacent day separators", () =>
            {
                var indices = chatDisplay.FillFlow.OfType<DaySeparator>().Select(ds => chatDisplay.FillFlow.IndexOf(ds));

                foreach (int i in indices)
                {
                    if (i < chatDisplay.FillFlow.Count && chatDisplay.FillFlow[i + 1] is DaySeparator)
                        return false;
                }

                return true;
            });

            checkScrolledToBottom();

            AddStep("countdown with custom message", () =>
            {
                MultiplayerClient.StartCountdown(new TournamentCountdown
                {
                    TimeRemaining = TimeSpan.FromSeconds(10),
                    Reason = "Pick phase"
                }).WaitSafely();
            });
        }

        private void sendRegularMessages()
        {
            AddStep("message from admin", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = admin,
                Content = "I am a wang!"
            }));

            AddStep("message from first user", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = firstUser,
                Content = "I am first user."
            }));

            AddStep("message from first user", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = firstUser,
                Content = "I plan to win!"
            }));

            AddStep("message from second user", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = secondUser,
                Content = "Not on my watch. Prepare to eat saaaaaaaaaand. Lots and lots of saaaaaaand."
            }));

            AddStep("message from admin", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = admin,
                Content = "Okay okay, calm down guys. Let's do this!"
            }));

            AddStep("message from long username", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = longUsernameUser,
                Content = "Hi guys, my new username is lit!"
            }));

            AddStep("message with new date", () => testChannel.AddNewMessages(new Message(messageIdSequence++)
            {
                Sender = longUsernameUser,
                Content = "Message from the future!",
                Timestamp = DateTimeOffset.Now
            }));
        }

        private void checkScrolledToBottom() =>
            AddUntilStep("is scrolled to bottom", () => chatDisplay.ScrolledToBottom);

        private partial class TestMatchChatDisplay : MatchChatDisplay
        {
            public TestMatchChatDisplay(Room room)
                : base(room, leaveChannelOnDispose: false)
            {
            }

            public DrawableChannel DrawableChannel => InternalChildren.OfType<DrawableChannel>().First();

            public ChannelScrollContainer ScrollContainer => DrawableChannel.ChildrenOfType<ChannelScrollContainer>().Single();

            public FillFlowContainer FillFlow => (FillFlowContainer)ScrollContainer.Child;

            public bool ScrolledToBottom => ScrollContainer.IsScrolledToEnd(1);
        }
    }
}
