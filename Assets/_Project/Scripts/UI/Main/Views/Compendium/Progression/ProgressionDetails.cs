using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ProgressionDetails : RishElement<ProgressionDetailsProps, ProgressionDetailsState>, IMountingListener, IPropsListener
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

            protected override Element Render() => Div.Create(
                className: "flex-grow-1",
                children: new Children
                {
                    VStack.Create(
                        className: "flex-grow-1",
                        gap: 4,
                        children: new Children
                        {
                            ProgressionHeader.Create(id: Props.id, level: State.level),
                            ProgressionUnlocks.Create(
                                id: Props.id,
                                level: State.level,
                                experience: State.experience,
                                nextTarget: State.nextTarget,
                                progress: State.progress)
                        }),
                    SmallButton.Create(
                        className: new ClassName
                        {
                            "position-absolute",
                            "top-0",
                            "right-0"
                        },
                        action: Sappy.CopyHyperlink,
                        icon: BasicIcons.Link),
                });

            [SapTarget]
            private void CopyHyperlink() => Hyperlinks.CopySkillHyperlink(Props.id);

            private void ExperienceState_OnUpdate(EventContext context, ExperienceState oldRow, ExperienceState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow.ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));
            }

            private void Setup() => Setup(ExperienceState.Get(Player.LocalEntityId).ExperienceStacks.FirstOrDefault(a => a.SkillId == Props.id));

            private void Setup(ExperienceStack stack)
            {
                if (stack == null) return;

                SetLevel(stack.Level);
                SetExperience(stack.CurrentExperience);
                SetNextTarget(stack.NextTarget);
                SetProgress(stack.CurrentLevelProgress);
            }
        }

        [RishValueType]
        public struct ProgressionDetailsProps
        {
            public int id;
        }

        [RishValueType]
        public struct ProgressionDetailsState
        {
            public int level;
            public int experience;
            public int nextTarget;
            public float progress;
        }
    }
}