using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class JoinChannelOverlay : RishElement<JoinChannelOverlayProps>
        {
            protected override Element Render() => VStack.Create(
                className: "join-channel-overlay",
                gap: 3,
                children: new Children
                {
                    H4.Create(className: "text-center", text: "Join Channel"),
                    SmallTabsAutoNavigator.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        tabs: new RishList<SmallTab>
                        {
                            new()
                            {
                                title = "Join",
                                content = JoinTabContent.Create(emptySlots: Props.emptySlots, close: SappyProps.Close)
                            },
                            new()
                            {
                                title = "Invites",
                                pip = Props.invites.Count > 0 ? Props.invites.Count : null,
                                content = InvitesTabContent.Create(invites: Props.invites, emptySlots: Props.emptySlots, close: SappyProps.Close)
                            }
                        })
                });
        }

        [RishValueType]
        public struct JoinChannelOverlayProps
        {
            public RishList<ChannelData> invites;
            public int emptySlots;
            public Action close;
        }
    }
}