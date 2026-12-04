using System;
using RishUI;
using RishUI.Events;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProjectItem : RishElement<ProjectItemProps, ProjectItemState>
        {
            protected override Element Render()
            {
                var isEmpty = !Props.entity.IsValid;

                return Div.Create(
                    className: "project-item",
                    children: new Children
                    {
                        ProjectItemButton.Create(
                            empty: isEmpty,
                            action: SappyProps.Action,
                            onHover: SappyState.SetHovered,
                            onPressed: SappyState.SetPressed),
                        isEmpty
                            ? Element.Null
                            : ProjectItemContent.Create(
                                entity: Props.entity,
                                name: Props.name,
                                extraInfo: Props.extraInfo,
                                status: Props.status,
                                hoveredStatus: Props.hoveredStatus,
                                progressBar: Props.progressBar,
                                inProgress: Props.inProgress,
                                hovered: State.hovered && !State.pressed)
                    });
            }
        }

        [RishValueType]
        public struct ProjectItemProps
        {
            public Element entity;
            public RishString name;
            public Element extraInfo;
            public Element status;
            public Element hoveredStatus;
            public Element progressBar;
            public bool inProgress;

            public Action action;
        }

        [RishValueType]
        public struct ProjectItemState
        {
            public bool hovered;
            public bool pressed;
        }
    }
}