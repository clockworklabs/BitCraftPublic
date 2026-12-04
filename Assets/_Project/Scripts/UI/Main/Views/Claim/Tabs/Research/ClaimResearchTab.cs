using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimResearchTab : RishElement<ClaimResearchTabProps>
    {
        protected override Element Render()
        {
            var children = new Children();
            for (var i = 1; i <= ClaimModalCommon.MaxResearchTiers; i++)
            {
                children.Add(TierContainer.Create(
                    key: (ulong)i,
                    claimEntityId: Props.claimEntityId,
                    localPlayerPermissions: Props.localPlayerPermissions,
                    tier: i,
                    onOverlay: OnOverlay));
            }

            return VStack.Create(
                gap: 3,
                className: "claim-active-tab",
                children: new Children
                {
                    Header.Create(
                        claimEntityId: Props.claimEntityId,
                        localPlayerPermissions: Props.localPlayerPermissions,
                        onOverlay: OnOverlay
                    ),
                    Div.Create(
                        className: "h-100",
                        children:
                        VScrollView.Create(
                            className: new ClassName
                            {
                                "claim-scroll-container",
                                "flex-grow-1",
                                "align-items-center",
                            },
                            children: children)),
#if !BITCRAFT_PRODUCTION
                    CheatModes.IsGameMaster
                        ? SmallButton.Create(action: () => SpacetimeService.conn.Reducers.CheatClaimTotemResearchAll(Props.claimEntityId), label: "Cheat Research All")
                        : Element.Null,
#endif
                });
        }

        private void OnOverlay(Element content) => Props.onOverlay?.Invoke(new ModalOverlay
        {
            border = RTLDetails.Balanced(),
            content = content
        });
    }

    [RishValueType]
    public struct ClaimResearchTabProps
    {
        public ulong claimEntityId;
        public ClaimMemberPermissionsCode localPlayerPermissions;

        [IgnoreComparison]
        public Action<ModalOverlay> onOverlay;
    }
}