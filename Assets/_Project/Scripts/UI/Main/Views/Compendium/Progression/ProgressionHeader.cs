using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        public partial class ProgressionHeader : RishElement<ProgressionHeaderProps, ProgressionHeaderState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => HStack.Create(
                className: "py-2",
                gap: 2,
                children: new Children
                {
                    ProfessionEmblem.Create(id: Props.id, size: ProfessionEmblem.Size.Large),
                    VStack.Create(
                        className: "flex-grow-1",
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(className: "alpha-70", text: $"Level {{0}}|~{Props.level}"),
                            H3.Create(text: State.name),
                            P.Create(className: "alpha-70", text: State.description),
                        })
                });

            private void InitState()
            {
                var desc = SkillDesc.Get(Props.id);

                SetName(desc.Name);
                SetDescription(desc.Description);
            }
        }

        [RishValueType]
        public struct ProgressionHeaderProps
        {
            public int id;
            public int level;
        }

        [RishValueType]
        public struct ProgressionHeaderState
        {
            public RishString name;
            public RishString description;
        }
    }
}