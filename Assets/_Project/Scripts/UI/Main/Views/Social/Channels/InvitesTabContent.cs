using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SocialModal
    {
        public partial class InvitesTabContent : RishElement<InvitesTabContentProps>, IPropsListener<InvitesTabContentProps>
        {
            void IPropsListener<InvitesTabContentProps>.PropsDidChange(InvitesTabContentProps? prev)
            {
                if (!prev.HasValue || prev.Value.invites.Count <= 0 || Props.invites.Count > 0) return;

                Close();
            }
            void IPropsListener<InvitesTabContentProps>.PropsWillChange() { }

            protected override Element Render()
            {
                Element content;
                if (Props.invites.Count <= 0)
                {
                    content = Empty.Create(className: "flex-grow-1", text: "You have no invites.");
                }
                else
                {

                    var disabled = Props.emptySlots <= 0;

                    var children = new Children();
                    foreach (var data in Props.invites)
                    {
                        children.Add(ChannelInviteItem.Create(data: data, disabled: disabled));
                    }

                    content = VScrollView.Create(
                        className: "flex-grow-1",
                        gap: 1,
                        children: children);
                }

                return VStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        content,
                        SmallButton.Create(
                            action: SappyProps.Close,
                            label: "Cancel",
                            type: SmallButton.Type.Secondary)
                    });


            }
        }

        [RishValueType]
        public struct InvitesTabContentProps
        {
            public RishList<ChannelData> invites;
            public int emptySlots;
            public Action close;
        }
    }
}