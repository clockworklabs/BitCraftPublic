using BitCraft.Global;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class ChannelMembersGroup : RishElement<ChannelMembersGroupProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                foreach (var entityId in Props.entityIds)
                {
                    children.Add(ChannelMemberItem.Create(
                        key: entityId,
                        channelEntityId: Props.channelEntityId,
                        playerEntityId: entityId,
                        rank: Props.rank,
                        localPlayerRank: Props.localPlayerRank));
                }

                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 3,
                            children: new Children
                            {
                                FlexibleRTL.Create(className: "flex-grow-1"),
                                IconLabel.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "text-gold"
                                    },
                                    icon: Props.rank.GetIcon(),
                                    label: Props.rank.GetName()),
                                FlexibleRTL.Create(className: "flex-grow-1")
                            }),
                        Grid.Create(gap: 2, alignment: Grid.Alignment.Left, children: children)
                    });
            }
        }

        [RishValueType]
        public struct ChannelMembersGroupProps
        {
            public ChatChannelPermission rank;
            public RishList<ulong> entityIds;
            public ulong channelEntityId;
            public ChatChannelPermission? localPlayerRank;
        }
    }
}