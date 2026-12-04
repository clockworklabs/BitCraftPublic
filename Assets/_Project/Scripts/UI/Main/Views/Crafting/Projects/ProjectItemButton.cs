using System;
using RishUI;
using RishUI.Events;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class ProjectItemButton : RishElement<ProjectItemButtonProps>
        {
            public ProjectItemButton()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
                RegisterCallback<PointerDownEvent>(OnPointerDown);
                RegisterCallback<PointerUpEvent>(OnPointerUp);
            }

            protected override Element Render() => AbstractButton.Create(
                action: SappyProps.Action,
                isDisabled: Props.empty,
                normal: ProjectItemContainer.Create(state: ProjectItemContainer.State.Normal),
                hovered: ProjectItemContainer.Create(state: ProjectItemContainer.State.Hovered),
                pressed: ProjectItemContainer.Create(state: ProjectItemContainer.State.Pressed));

            private void OnHoverStart(HoverStartEvent evt) => OnHover(true);
            private void OnHoverEnd(HoverEndEvent evt) => OnHover(false);

            private void OnPointerDown(PointerDownEvent evt) => OnPressed(true);
            private void OnPointerUp(PointerUpEvent evt) => OnPressed(false);
        }

        [RishValueType]
        public struct ProjectItemButtonProps
        {
            public bool empty;

            public Action action;
            public Action<bool> onHover;
            public Action<bool> onPressed;
        }
    }
}