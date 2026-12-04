using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProjectItemContainer : RishElement<ProjectItemBackgroundProps>
        {
            public enum State { Normal, Hovered, Pressed }

            protected override Element Render()
            {
                return Square.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "themed",
                        Props.state switch
                        {
                            State.Normal => "tint-white--0",
                            State.Hovered => "tint-azure",
                            State.Pressed => "tint-white--0"
                        }
                    },
                    radius: 2,
                    children: Square.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "pointer-ignore",
                            "themed",
                            Props.state switch
                            {
                                State.Normal => "tint-azure--1",
                                State.Hovered => "tint-azure--0",
                                State.Pressed => "tint-azure"
                            }
                        },
                        radius: 2,
                        outline: true));
            }
        }

        [RishValueType]
        public struct ProjectItemBackgroundProps
        {
            public ProjectItemContainer.State state;
        }
    }
}