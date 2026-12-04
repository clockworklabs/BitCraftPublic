using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    // TODO: Old copy and paste from Claim RemoveMemberOverlay. We need to clean RentalTerminal.
    public partial class RemoveMemberOverlay : RishElement<RemoveMemberOverlayProps>
    {
        protected override Element Render()
        {
            return Modal.Overlay.Create(
                className: Props.overlayClassName,
                border: RTLDetails.Balanced(),
                content: Content.Create(props: Props));
        }

        public partial class Content : RishElement<RemoveMemberOverlayProps>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 3,
                    className: new ClassName(Props.viewClassName)
                    {
                        "align-items-center",
                        "text-center"
                    },
                    children: new Children
                    {
                        Props.title.IsEmpty ? Element.Null : H4.Create(text: Props.title),
                        Props.subTitle.IsEmpty ? Element.Null : H6.Create(text: Props.subTitle),
                        Props.actionResult.IsEmpty ? Element.Null : P.Create(text: Props.actionResult),
                        MemberContainer.Create(
                            memberData: Props.memberData,
                            portraitType: ClaimModalCommon.GetClaimMemberPortrait(Props.claimEntityId,
                                Props.memberData.EntityId),
                            contentGap: 3),
                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: $"Remove",
                                    action: () => Props.confirmRemoveMemberAction(Props.memberData)),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: Props.cancelRemoveMemberAction)
                            })
                    });
            }
        }
    }

    [RishValueType]
    public struct RemoveMemberOverlayProps
    {
        public ulong claimEntityId;

        public RishString title;
        public RishString subTitle;
        public RishString actionResult;

        public ClassName viewClassName;
        public ClassName overlayClassName;
        public MemberData memberData;

        [IgnoreComparison] public Action<MemberData> confirmRemoveMemberAction;
        [IgnoreComparison] public Action cancelRemoveMemberAction;
    }

}