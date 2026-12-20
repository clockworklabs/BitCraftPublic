using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RevokeRankOverlay : RishElement<RevokeRankOverlayProps, RevokeRankOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "empire-modal-overlays",
                    "text-center",
                    "themed",
                    "text-azure"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: "Revoke Rank"),
                    H6.Create(
                        className: "text-red",
                        text: $"This action will revoke both {{0}}'s title and authorizations within your empire.|~{Props.playerName}"),
                    P.Create(text: $"Do you want to revoke Rank {{0}}, \"{{1}}\", from {{2}}?|~{Props.rank}|~{Props.rankTitle}|~{Props.playerName}"),
                    HStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "flex-basis-50",
                                label: "Revoke",
                                irreversible: true,
                                action: OnRevokeButtonClicked),
                            SmallButton.Create(
                                className: "flex-basis-50",
                                type: SmallButton.Type.Secondary,
                                label: "Cancel",
                                action: OnCancelButtonClicked)
                        })
                });

            private void InitState()
            {
                var empireRankState = SpacetimeService.global.Db.EmpireRankState.EmpireEntityId.Filter(Props.empireEntityId).FirstOrDefault(x => x.IsCitizen);
                if (empireRankState != null)
                {
                    SetCitizenRank(empireRankState.Rank);
                }
            }

            private void OnRevokeButtonClicked()
            {
                RequestManager.Shared.EmpireSetPlayerRank(Props.empireEntityId, Props.playerEntityId, State.citizenRank); // The server will set it to Noble instead of Citizen when applicable

                Props.overlayChangedAction?.Invoke(Element.Null);
            }

            private void OnCancelButtonClicked() => Props.overlayChangedAction?.Invoke(Element.Null);
        }

        [RishValueType]
        public struct RevokeRankOverlayProps
        {
            public ulong empireEntityId;
            public byte rank;
            public RishString rankTitle;
            public RishString playerName;
            public ulong playerEntityId;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }

        [RishValueType]
        public struct RevokeRankOverlayState
        {
            public byte citizenRank;
        }
    }
}