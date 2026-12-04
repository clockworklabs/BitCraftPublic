using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProjectItemContent : RishElement<ProjectItemContentProps>
        {
            protected override Element Render()
            {
                var inProgress = Props.progressBar.IsValid;

                return HStack.Create(
                    className: new ClassName
                    {
                        "absolute-fill",
                        "p-3",
                        "align-items-center",
                        "themed",
                        Props.hovered
                            ? "text-paper"
                            : "text-azure",
                        "pointer-ignore"
                    },
                    gap: 2,
                    children: new Children
                    {
                        Props.entity,
                        VStack.Create(
                            className: "flex-grow-1",
                            gap: 1,
                            children: new Children
                            {
                                H6.Create(text: Props.name),
                                Props.extraInfo,
                                inProgress
                                    ? Div.Create(
                                        className: "mr-4",
                                        children: Props.progressBar)
                                    : Element.Null
                            }),
                        Div.Create(
                            className: new ClassName
                            {
                                "project-status",
                                "align-self-start",
                                "align-items-center",
                                "justify-content-center"
                            },
                            children: Props.hovered && Props.hoveredStatus.IsValid
                                ? Props.hoveredStatus
                                : Props.status)
                    });
            }
        }

        [RishValueType]
        public struct ProjectItemContentProps
        {
            public Element entity;
            public RishString name;
            public Element extraInfo;
            public Element status;
            public Element hoveredStatus;
            public Element progressBar;

            public bool inProgress;
            public bool hovered;
        }
    }
}