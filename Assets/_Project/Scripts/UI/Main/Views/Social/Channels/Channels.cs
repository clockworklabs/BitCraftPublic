using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BitCraft.Global;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class Channels : RishElement<ChannelsProps, ChannelsState>, IMountingListener
        {
            public const int MAX_CHAT_CHANNELS_PER_PLAYER = 5; // Matches the value with the same name in the server. TODO: Move to a table.
            public const int MAX_MEMBERS_PER_CHAT_CHANNELS = 500; // Matches the value with the same name in the server. TODO: Move to a table.

            void IMountingListener.ElementDidMount()
            {
                PlayerChatChannels.OnInvitesUpdate.Add(Sappy.SetInvites);
                PlayerChatChannels.OnChannelsUpdate.Add(Sappy.SetChannels);

                InitialSetup();
            }
            void IMountingListener.ElementWillUnmount()
            {
                PlayerChatChannels.OnInvitesUpdate.Remove(Sappy.SetInvites);
                PlayerChatChannels.OnChannelsUpdate.Remove(Sappy.SetChannels);
            }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 3,
                children: new Children
                {
                    ChannelsList.Create(channels: State.channels, inspectAction: Sappy.Inspect, leaveAction: Sappy.StartLeave),
                    HStack.Create(
                        gap: 1,
                        children: new Children
                        {
                            SmallButton.Create(
                                key: 1,
                                className: "flex-basis-50",
                                action: Sappy.StartJoinChannel,
                                label: "Join a Channel",
                                pip: State.invites.Count),
                            SimpleTooltip.Create(
                                text: State.isOwner ? "You can only be the owner of one chat channel at a time" : null,
                                content: SmallButton.Create(
                                    key: 2,
                                    className: "flex-basis-50",
                                    action: Sappy.StartCreateChannel,
                                    label: "Create a Channel",
                                    disabled: State.isOwner))
                        })
                });

            [SapTarget]
            private void Inspect(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    OnInspection(ChannelInspection.Create(entityId: entityId, onOverlay: SappyProps.OnOverlay, goBack: Sappy.CloseInspection));
                }
            }

            [SapTarget]
            private void StartLeave(ulong entityId)
            {
                using (ManagedContext.New())
                {
                    OnOverlay(LeaveChannelOverlay.Create(entityId: entityId, close: Sappy.CloseOverlay));
                }
            }

            [SapTarget]
            private void StartJoinChannel()
            {
                using (ManagedContext.New())
                {
                    SetShowingJoinOverlay(true);
                    OnOverlay(JoinChannelOverlay.Create(invites: State.invites, emptySlots: MAX_CHAT_CHANNELS_PER_PLAYER - State.channels.Count, close: Sappy.CloseOverlay));
                }
            }

            [SapTarget]
            private void StartCreateChannel() => Inspect(0);

            [SapTarget]
            private void CloseOverlay()
            {
                SetShowingJoinOverlay(false);
                OnOverlay(Element.Null);
            }

            [SapTarget]
            private void CloseInspection() => OnInspection(Element.Null);

            private void InitialSetup()
            {
                SetInvites(PlayerChatChannels.GetInvites());
                SetChannels(PlayerChatChannels.GetChannels());
            }

            [SapTarget]
            private void SetInvites(ReadOnlyCollection<ChatChannelData> value)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<ChannelData>();
                    foreach (var data in value)
                    {
                        result.Add(data);
                    }

                    SetInvites(result);
                }

                if (State.showingJoinOverlay)
                {
                    StartJoinChannel();
                }
            }

            [SapTarget]
            private void SetChannels(ReadOnlyCollection<ChatChannelData> value)
            {
                using (ManagedContext.New())
                {
                    var result = new RishList<ChannelData>();
                    foreach (var data in value)
                    {
                        result.Add(data);
                    }

                    SetChannels(result);
                }

                SetIsOwner(value.Any(d => d.rank is ChatChannelPermission.Owner));

                if (State.showingJoinOverlay)
                {
                    StartJoinChannel();
                }
            }
        }

        public struct ChannelData
        {
            public ulong entityId;
            public RishString name;
            public ChatChannelPermission rank;

            public ChannelData(ChannelData other)
            {
                entityId = other.entityId;
                name = other.name;
                rank = other.rank;
            }
            public ChannelData(ChatChannelData other)
            {
                entityId = other.entityId;
                name = other.name;
                rank = other.rank;
            }

            public static implicit operator ChannelData(ChatChannelData data) => new(data);
        }

        [RishValueType]
        public struct ChannelsProps
        {
            public Action<Element> onInspection;
            public Action<Element> onOverlay;
        }

        [RishValueType]
        public struct ChannelsState
        {
            public bool isOwner;
            public bool showingJoinOverlay;
            public RishList<ChannelData> channels;
            public RishList<ChannelData> invites;
        }
    }
}