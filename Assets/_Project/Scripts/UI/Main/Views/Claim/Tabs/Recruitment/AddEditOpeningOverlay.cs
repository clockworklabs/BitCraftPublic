using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ClaimRecruitmentTab
    {
        public partial class AddEditOpeningOverlay : RishElement<AddEditOpeningOverlayProps, AddEditOpeningOverlayState>, IPropsListener
        {
            private const int MaxQuantity = 999;

            void IPropsListener.PropsDidChange()
            {
                Setup(ClaimRecruitmentState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var skillsOptions = new RishList<DropdownOption>();
                foreach (var skillId in SkillDesc.ProfessionalSkillIds)
                {
                    if (!SkillDesc.TryGet(skillId, out var skill))
                    {
                        continue;
                    }

                    skillsOptions.Add(new DropdownOption
                    {
                        label = skill.Name,
                        icon = skill.IconAssetName
                    });
                }

                return VStack.Create(
                    gap: 3,
                    className: new ClassName
                    {
                        "claim-overlay",
                        "claim-confirm-overlay-view",
                        "text-center",
                    },
                    children: new Children
                    {
                        H4.Create(text: Props.entityId > 0 ? "Edit Opening" : "Add New Opening"),
                        P.Create(text: "Players fitting these requirements will be able to automatically join your claim by accepting this opening."),
                        HStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(
                                    className: new ClassName
                                    {
                                        "recruit-opening-input-label",
                                        "text-middle-center"
                                    },
                                    text: "Profession"),
                                Div.Create(className: "flex-fill",
                                    children: Dropdown.Create(
                                        index: State.skillIndex,
                                        placeholder: "Any Profession",
                                        options: skillsOptions,
                                        action: SetSkillIndex))
                            }),
                        HStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(
                                    className: new ClassName
                                    {
                                        "text-middle-center",
                                        "recruit-opening-input-label"
                                    },
                                    text: "Min. Level"),
                                Div.Create(
                                    className: "flex-fill",
                                    children: NumericInput.Create(
                                        value: State.minLevel,
                                        step: 1,
                                        range: new Vector2Int(1, ExperienceStack.MaxLevel),
                                        onChange: SetMinLevel))
                            }),
                        HStack.Create(
                            gap: 3,
                            children: new Children
                            {
                                H6.Create(
                                    className: new ClassName
                                    {
                                        "text-middle-center",
                                        "recruit-opening-input-label"
                                    },
                                    text: "Quantity"),
                                Div.Create(
                                    className: "flex-fill",
                                    children: NumericInput.Create(
                                        value: State.quantity,
                                        step: 1,
                                        range: new Vector2Int(1, MaxQuantity),
                                        onChange: SetQuantity))
                            }),
                        Props.entityId > 0
                            ? SmallButton.Create(
                                className: "w-100",
                                label: "Remove Opening",
                                irreversible: true,
                                action: RemoveOpening)
                            : Element.Null,
                        HStack.Create(
                            gap: 2,
                            className: "w-100",
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Primary,
                                    label: Props.entityId > 0 ? "Save" : "Add",
                                    action: Confirm),
                                SmallButton.Create(
                                    className: "flex-fill",
                                    type: SmallButton.Type.Secondary,
                                    label: "Cancel",
                                    action: CloseOverlay)
                            })
                    });
            }

            private void RemoveOpening()
            {
                RequestManager.Shared.DeleteRecruitmentOffer(Props.entityId);
                CloseOverlay();
            }

            private void Confirm()
            {
                if (Props.entityId > 0)
                {
                    RequestManager.Shared.DeleteRecruitmentOffer(Props.entityId);
                }

                RequestManager.Shared.CreateRecruitmentOffer(
                    Props.claimEntityId,
                    State.skillIndex < 0 ? SkillDesc.Any : SkillDesc.ProfessionalSkillIds[State.skillIndex],
                    Mathf.Max(1, State.minLevel),
                    Mathf.Max(1, State.quantity),
                    false);

                CloseOverlay();
            }

            private void CloseOverlay() => Props.closeOverlayAction?.Invoke();

            private void Setup(ClaimRecruitmentState state)
            {
                SetSkillIndex(SkillDesc.ProfessionalSkillIds.IndexOf(state?.RequiredSkillId ?? SkillDesc.Any));
                SetMinLevel(state?.RequiredSkillLevel ?? 1);
                SetQuantity(state?.RemainingStock ?? 1);
            }
        }

        [RishValueType]
        public struct AddEditOpeningOverlayProps
        {
            public ulong claimEntityId;
            public ulong entityId;

            [IgnoreComparison]
            public Action closeOverlayAction;
        }

        [RishValueType]
        public struct AddEditOpeningOverlayState
        {
            public int skillIndex;
            public int minLevel;
            public int quantity;
        }
    }
}