using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class Dropdown : RishElement<DropdownProps>
    {
        public enum MenuSide { Bottom, Top, Right, Left }
        public enum InputState { Normal, Hovered, Pressed, Disabled }

        protected override Element Render()
        {
            var selectionIndex = -1;
            for (int i = 0, n = Props.options.Count; i < n; i++)
            {
                if (Props.options[i].index != Props.index) continue;
                selectionIndex = i;
                break;
            }
            if (selectionIndex < 0)
            {
                selectionIndex = Props.index;
            }

            var isPlaceholder = selectionIndex < 0 || selectionIndex >= Props.options.Count;
            if (isPlaceholder && Props.placeholder.IsEmpty)
            {
                selectionIndex = 0;
                isPlaceholder = false;
            }

            var selectedOption = isPlaceholder ? Props.placeholder : Props.options[selectionIndex];

            return AbstractDropdown.Create(
                interactable: !Props.disabled,
                options: Props.options,
                menuName: Props.menuAttributes.name,
                menuClassName: Props.menuAttributes.className,
                menuStyle: Props.menuAttributes.style,
                menuSide: (AbstractDropdown.MenuSide)Props.menuSide,
                optionHeight: Props.optionHeight,
                index: selectionIndex,
                action: Sappy.Action.Callback,
                normal: Content.Create(
                    attributes: Props.attributes,
                    option: selectedOption,
                    isPlaceholder: isPlaceholder),
                hovered: Content.Create(
                    attributes: Props.attributes,
                    option: selectedOption,
                    isPlaceholder: isPlaceholder,
                    state: InputState.Hovered),
                pressed: Content.Create(
                    attributes: Props.attributes,
                    option: selectedOption,
                    isPlaceholder: isPlaceholder,
                    state: InputState.Pressed),
                disabled: Content.Create(
                    attributes: Props.attributes,
                    option: selectedOption,
                    isPlaceholder: isPlaceholder,
                    state: InputState.Disabled),
                open: Content.Create(
                    attributes: Props.attributes,
                    option: selectedOption,
                    isPlaceholder: isPlaceholder,
                    state: InputState.Pressed,
                    open: true),
                onOpen: SappyProps.OnOpen);
        }

        [SapTarget]
        private void Action(int index)
        {
            if (Props.index == index && !Props.placeholder.IsEmpty)
            {
                index = -1;
            }

            RishAction(index);
        }
    }

    [RishValueType]
    public struct DropdownProps
    {
        [Expand]
        public VisualAttributes attributes;
        [Expand]
        public VisualAttributes menuAttributes;

        public Dropdown.MenuSide menuSide;
        [DefaultValue(80)]
        public float optionHeight;

        public bool disabled;
        public RishString placeholder;
        public RishList<DropdownOption> options;
        public int index;

        public Action<int> action;
        public Action<bool> onOpen;
    }
}