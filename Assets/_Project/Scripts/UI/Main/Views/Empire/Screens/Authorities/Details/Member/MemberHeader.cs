using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class MemberHeader : RishElement<MemberHeaderProps>
        {
            protected override Element Render() => Div.Create(
                children: new Children
                {
                    VStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            Portrait.Create(type: Portrait.Type.NonClaimMember, playerEntityId: Props.playerEntityId),
                            HStack.Create(
                                className: "flex-grow-1",
                                gap: 3,
                                children: new Children
                                {
                                    FlexibleRTL.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "themed",
                                            "tint-sand"
                                        },
                                        customColor: true),
                                    H4.Create(text: Props.isEditable ? "Editing" : Props.rankTitle, skipI18N: !Props.isEditable),
                                    FlexibleRTL.Create(
                                        className: new ClassName
                                        {
                                            "flex-grow-1",
                                            "themed",
                                            "tint-sand"
                                        },
                                        customColor: true)
                                }),
                            H3.Create(text: Props.playerName, skipI18N: true),
                            H5.Create(text: Props.playerTitle, skipI18N: true),
                            H5.Create(text: $"{Props.playerEntityId}", skipI18N: true)
                        }
                    ),
                    Props.isEditable
                        ? !Global.EmpireRankState.IsCitizenRank(Props.rank)
                            ? SmallButton.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "top-0",
                                    "right-0",
                                },
                                type: SmallButton.Type.Secondary,
                                label: "Revoke Rank",
                                action: OnRevokeRankClicked)
                            : Element.Null
                        : RankBadge.Create(Props.rank),
                });

            private void OnRevokeRankClicked()
            {
                using (ManagedContext.New())
                {
                    Props.overlayChangedAction?.Invoke(new ModalOverlay
                    {
                        border = RTLDetails.Balanced(),
                        content = RevokeRankOverlay.Create(
                            empireEntityId: Props.empireEntityId,
                            rank: Props.rank,
                            rankTitle: Props.rankTitle,
                            playerName: Props.playerName,
                            playerEntityId: Props.playerEntityId,
                            overlayChangedAction: Props.overlayChangedAction)
                    });
                }
            }
        }

        [RishValueType]
        public struct MemberHeaderProps
        {
            public ulong empireEntityId;
            public ulong playerEntityId;
            public byte rank;
            public RishString rankTitle;
            public RishString playerName;
            public RishString playerTitle;
            public bool isEditable;

            [IgnoreComparison]
            public Action<string> changeAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayChangedAction;
        }
    }
}