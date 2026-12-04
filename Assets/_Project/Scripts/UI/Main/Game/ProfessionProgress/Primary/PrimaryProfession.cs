using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class PrimaryProfession : RishElement<PrimaryProfessionProps, PrimaryProfessionState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
        }

        void IPropsListener.PropsDidChange() => Setup();
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!SkillDesc.TryGet(Props.id, out var desc)) return Element.Null;

            Tier levelTier = Mathf.Clamp(State.level / 10, 1, Tier.Max);

            return LargeTooltip.Create(
                anchor: TooltipAnchor.RightMiddle,
                showTip: true,
                tooltip: new LargeTooltip.Details
                {
                    borderDetails = RTLDetails.Complex(),
                    content = Tooltip.Create(entityId: Props.entityId, id: Props.id)
                },
                content: Square.Create(
                    className: new ClassName
                    {
                        "profession-tile",
                        "themed",
                        "tint-wine--20"
                    },
                    radius: 2,
                    outline: true,
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "position-absolute",
                                "left-50",
                                "translate-x"
                            },
                            children: ProfessionEmblem.Create(id: Props.id, size: ProfessionEmblem.Size.Medium)),
                        VStack.Create(
                            className: "p-3",
                            gap: 2,
                            children: new Children
                            {
                                VStack.Create(
                                    gap: 3,
                                    children: new Children
                                    {
                                        HStack.Create(
                                            className: "justify-content-between",
                                            children: new Children
                                            {
                                                Square.Create(
                                                    className: new ClassName
                                                    {
                                                        "profession-tile-level",
                                                        $"tint-{levelTier}--40",
                                                        "justify-content-center",
                                                        "align-items-center"
                                                    },
                                                    children: H6.Create(className: $"text-{levelTier}", text: $"{State.level}")),
                                                SmallButton.Create(
                                                    action: OpenCompendium,
                                                    icon: BasicIcons.Branch,
                                                    type: SmallButton.Type.Secondary)
                                            }),
                                        VStack.Create(
                                            gap: 2,
                                            children: new Children
                                            {
                                                H6.Create(className: "text-center", text: desc.Name),
                                                SimpleProgressBar.Create(value: State.progress)
                                            })
                                    }),
                                HStack.Create(
                                    className: "align-self-center",
                                    gap: 1,
                                    children: new Children
                                    {
                                        Pocket.Create(playerEntityId: Props.entityId, skillId: Props.id),
                                        CharacterEquipmentTab.EquipmentPocket.Create(entityId: Props.entityId, presetIndex: 0, slot: EquipmentSlot.GetCharmEquipmentSlot(Props.id)),
                                        CharacterEquipmentTab.EquipmentPocket.Create(entityId: Props.entityId, presetIndex: 0, slot: EquipmentSlot.GetInstrumentEquipmentSlot(Props.id)),
                                    })
                            })
                    }));
        }

        private void OpenCompendium() => UIState.Open(
            ModalType.Compendium,
            new CompendiumModalProps
            {
                initialTab = CompendiumModal.Tab.Progression
            });

        private void ExperienceState_OnUpdate(EventContext context, ExperienceState oldRow, ExperienceState newRow)
        {
            if (newRow.EntityId != Props.entityId)
            {
                return;
            }

            Setup(newRow.ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
        }

        private void Setup() => Setup(ExperienceState.Get(Props.entityId).ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));

        private void Setup(ExperienceStack stack)
        {
            if (stack == null) return;

            SetLevel(stack.Level);
            SetProgress(stack.CurrentLevelProgress);
        }
    }

    [RishValueType]
    public struct PrimaryProfessionProps
    {
        [DefaultCode("Player.LocalEntityId")]
        public ulong entityId;
        public int id;
    }

    [RishValueType]
    public struct PrimaryProfessionState
    {
        public int level;
        public float progress;
    }
}