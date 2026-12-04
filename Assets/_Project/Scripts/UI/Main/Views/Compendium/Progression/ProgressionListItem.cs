using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionListItem : RishElement<ProgressionListItemProps, ProgressionListItemState>, IMountingListener, IPropsListener<ProgressionListItemProps>
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
            }

            void IPropsListener<ProgressionListItemProps>.PropsDidChange(ProgressionListItemProps? prev)
            {
                if (prev.HasValue && prev.Value.id == Props.id) return;

                Setup();
            }
            void IPropsListener<ProgressionListItemProps>.PropsWillChange() { }

            protected override Element Render() => InteractableSimpleContainer.Create(
                action: Sappy.DoAction,
                highlighted: Props.selected,
                content: HStack.Create(
                    className: new ClassName
                    {
                        "align-items-center",
                        "px-3"
                    },
                    gap: 3,
                    children: new Children
                    {
                        ProfessionEmblem.Create(id: Props.id, size: ProfessionEmblem.Size.Medium),
                        HStack.Create(
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "align-items-center"
                            },
                            children: new Children
                            {
                                H6.Create(className: "flex-grow-1", text: State.name),
                                P.Create(text: $"{State.level}")
                            })
                    }));

            [SapTarget]
            private void DoAction() => OnSelection(Props.id);

            private void ExperienceState_OnUpdate(EventContext context, ExperienceState oldRow, ExperienceState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;
                Setup(newRow.ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
            }

            private void Setup()
            {
                var desc = SkillDesc.Get(Props.id);
                SetName(desc?.Name);
                Setup(ExperienceState.Get(Player.LocalEntityId).ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
            }

            private void Setup(ExperienceStack stack)
            {
                if (stack == null) return;

                SetLevel(stack.Level);
            }
        }

        [RishValueType]
        public struct ProgressionListItemProps
        {
            public int id;
            public bool selected;
            public Action<int> onSelection;
        }

        [RishValueType]
        public struct ProgressionListItemState
        {
            public RishString name;
            public int level;
        }
    }
}