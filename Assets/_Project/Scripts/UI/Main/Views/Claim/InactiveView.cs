using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class ClaimModalView {
        public partial class InactiveView : RishElement<InactiveViewProps>
        {
            protected override Element Render() => VStack.Create(
                gap: 4,
                className: new ClassName
                {
                    "inactive-claim-view",
                    "justify-content-center",
                    "align-items-center",
                    "text-center"
                },
                children: new Children
                {
                    //icon
                    Div.Create(
                        className: new ClassName
                        {
                            "activate-claim-icon",
                            "align-items-center"
                        },
                        children: new Children
                        {
                            Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "themed",
                                    "tint-white--4",
                                    "dm-tint-white--6"
                                },
                                spriteAddress: "UI/claim-activate-icon-background"),
                            Div.Create(className: "inactive-exclaim-icon", children: Icon.Create(size: 6, symbol: BasicIcons.Exclaim))
                        }),
                    H4.Create(text: "This claim is not active"),
                    H6.Create(text: "Activate this claim to protect your encompassed structures."),
                    P.Create(className: "claim-inactive-desc", text: "Whoever activates a claim totem will become the claim owner by default. Ownership can be reassigned on to another claim member."),
                    // This Div is needed to avoid layout flickering when hovering the mouse in Unity < 6
                    Div.Create(children: LargeButton.Create(
                        type: LargeButton.Type.Primary,
                        label: "Activate",
                        action: Sappy.ActivateClaim))
                });
            
            [SapTarget]
            private void ActivateClaim() => RequestManager.Shared.ClaimTakeOwnership(Props.claimEntityId);
        }

        [RishValueType]
        public struct InactiveViewProps
        {
            public ulong claimEntityId;
        }
    }
}