using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class AuthorityDetails : RishElement<AuthorityDetailsProps>
        {
            protected override Element Render() => ComplexContainer.Create(
                className: new ClassName
                {
                    "empire-authority-details",
                    "flex-grow-1",
                    "p-5"
                },
                content: Props.selectedEmpireRankStateEntityId > 0
                    ? RankView.Create(
                        localPlayerRank: Props.localPlayerRank,
                        empireRankStateEntityId: Props.selectedEmpireRankStateEntityId)
                    : Props.selectedPlayerEntityId > 0
                        ? MemberView.Create(
                            localPlayerRank: Props.localPlayerRank,
                            playerEntityId: Props.selectedPlayerEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                        : Props.addAuthorityEmpireRankStateEntityId > 0
                            ? AddAuthorityView.Create(empireRankStateEntityId: Props.addAuthorityEmpireRankStateEntityId)
                            : Element.Null,
                borderDetails: RTLDetails.Complex()
            );
        }

        [RishValueType]
        public struct AuthorityDetailsProps
        {
            public byte? localPlayerRank;
            public ulong selectedEmpireRankStateEntityId;
            public ulong selectedPlayerEntityId;
            public ulong addAuthorityEmpireRankStateEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }
    }
}