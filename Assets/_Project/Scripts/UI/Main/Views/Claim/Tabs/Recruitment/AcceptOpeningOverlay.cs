using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRecruitmentTab
    {
        public partial class AcceptOpeningOverlay : RishElement<AcceptOpeningOverlayProps, AcceptOpeningOverlayState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimRecruitmentState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!SkillDesc.TryGet(State.skillId, out var skillDesc) &&
                   State.skillId != SkillDesc.Any) return Element.Null;

                return VStack.Create(
                    gap: 4,
                    className: new ClassName
                    {
                        "claim-overlay",
                        "text-center",
                        "claim-confirm-overlay-view"
                    },
                    children: new Children
                    {
                        H4.Create(text: "Accept Opening"),
                        VStack.Create(
                            gap: 2,
                            className: new ClassName
                            {
                                "w-100",
                                "align-items-center",
                            },
                            children: new Children
                            {
                                Div.Create(
                                    className: new ClassName
                                    {
                                        "themed",
                                        "tint-azure"
                                    },
                                    children: Icon.Create(
                                        size: 6,
                                        symbol: State.skillId == SkillDesc.Any ?
                                            BasicIcons.SmallProfession :
                                            skillDesc.IconAssetName
                                    )),
                                H6.Create(text: State.skillId == SkillDesc.Any ?
                                    "Any Profession" :
                                    skillDesc.Name),
                                P.Create(text: $"Level {{0}}+|~{State.minLevel}")
                            }),

                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: "Join Claim",
                                    action: Confirm),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: CloseOverlay)
                            })
                    });
            }

            private void Confirm()
            {
                RequestManager.Shared.ClaimApplyForRecruitment(Props.entityId);
                CloseOverlay();
            }
            private void CloseOverlay() => Props.closeOverlayAction?.Invoke();

            private void Setup(ClaimRecruitmentState state)
            {
                SetSkillId(state?.RequiredSkillId ?? SkillDesc.Any);
                SetMinLevel(state?.RequiredSkillLevel ?? 1);
                SetQuantity(state?.RemainingStock ?? 1);
            }
        }

        [RishValueType]
        public struct AcceptOpeningOverlayProps
        {
            // public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action closeOverlayAction;
        }

        [RishValueType]
        public struct AcceptOpeningOverlayState
        {
            public int skillId;
            public int minLevel;
            public int quantity;
        }
    }
}