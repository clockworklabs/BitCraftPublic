using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelsList : RishElement<ChannelsListProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                for (var i = 0; i < Props.channels.Count; i++)
                {
                    var data = Props.channels[i];
                    children.Add(ChannelItem.Create(
                        key: data.entityId,
                        entityId: data.entityId,
                        name: data.name,
                        rank: data.rank,
                        slotIndex: i,
                        inspectAction: SappyProps.InspectAction,
                        leaveAction: SappyProps.LeaveAction));
                }

                for (var i = Channels.MAX_CHAT_CHANNELS_PER_PLAYER - children.Count; i > 0; i--)
                {
                    children.Add(ChannelItem.Create(key: (ulong)i, entityId: 0));
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 1,
                    children: children);
            }
        }

        [RishValueType]
        public struct ChannelsListProps
        {
            public RishList<ChannelData> channels;

            public Action<ulong> inspectAction;
            public Action<ulong> leaveAction;
        }
    }
}