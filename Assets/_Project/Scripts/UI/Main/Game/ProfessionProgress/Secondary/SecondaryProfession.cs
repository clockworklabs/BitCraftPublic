using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SecondaryProfession : RishElement<SecondaryProfessionProps, SecondaryProfessionState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate += OnExperienceUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.ExperienceState.OnUpdate -= OnExperienceUpdate;
        }

        void IPropsListener.PropsDidChange() => Setup();
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (!SkillDesc.TryGet(Props.id, out var desc)) return Element.Null;

            Tier levelTier = Mathf.Clamp(State.level / 10, 1, Tier.Max);

            return Square.Create(
                className: new ClassName
                {
                    "themed",
                    "tint-wine--20",
                    "p-3"
                },
                radius: 2,
                outline: true,
                children: HStack.Create(
                    className: "align-items-center",
                    gap: 3,
                    children: new Children
                    {
                        Icon.Create(
                            size: 4,
                            symbol: desc.IconAssetName),
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 3,
                            children: new Children
                            {
                                HStack.Create(
                                    gap: 2,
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
                                        VStack.Create(
                                            className: "flex-grow-1",
                                            gap: 1,
                                            children: new Children
                                            {
                                                H6.Create(text: desc.Name),
                                                HStack.Create(
                                                    gap: 1,
                                                    children: new Children
                                                    {
                                                        P.Create(text: $"{State.currentExperience}"),
                                                        P.Create(className: "alpha-60", text: "/"),
                                                        P.Create(className: "alpha-60", text: $"{State.nextTargetExperience}"),
                                                        P.Create(text: "EXP")
                                                    })
                                            }),
                                        SmallButton.Create(
                                            action: OpenCompendium,
                                            icon: BasicIcons.Branch,
                                            type: SmallButton.Type.Secondary)
                                    }),
                                SimpleProgressBar.Create(value: State.progress)
                            })
                    }));
        }

        private static void OpenCompendium() => UIState.Open(
            ModalType.Compendium,
            new CompendiumModalProps
            {
                initialTab = CompendiumModal.Tab.Progression
            });

        private void OnExperienceUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
        {
            if (newValue.EntityId != Props.entityId)
            {
                return;
            }

            Setup(newValue.ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
        }

        private void Setup() => Setup(ExperienceState.Get(Props.entityId).ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));

        private void Setup(ExperienceStack stack)
        {
            if (stack == null) return;

            SetLevel(stack.Level);
            SetCurrentExperience(stack.CurrentExperience);
            SetNextTargetExperience(stack.NextTarget);
            SetProgress(stack.CurrentLevelProgress);
        }
    }

    [RishValueType]
    public struct SecondaryProfessionProps
    {
        [DefaultCode("Player.LocalEntityId")]
        public ulong entityId;
        public int id;
    }

    [RishValueType]
    public struct SecondaryProfessionState
    {
        public int level;
        public int currentExperience;
        public int nextTargetExperience;
        public float progress;
    }
}