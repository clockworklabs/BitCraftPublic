using System;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class SmallDropdown : RishElement<SmallDropdownProps>
    {
        public enum MenuSide { Bottom, Top, Right, Left }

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
            if (isPlaceholder && Props.emptyPlaceholder)
            {
                selectionIndex = 0;
                isPlaceholder = false;
            }

            var selectedOption = isPlaceholder
                ? new DropdownOption
                {
                    icon = Props.placeholderIcon,
                    label = Props.placeholderLabel
                }
                : Props.options[selectionIndex];

            return AbstractDropdown.Create(
                interactable: !Props.disabled,
                options: Props.options,
                menuName: Props.menuAttributes.name,
                menuClassName: Props.menuAttributes.className,
                menuStyle: Props.menuAttributes.style,
                menuSide: (AbstractDropdown.MenuSide)Props.menuSide,
                index: selectionIndex,
                action: Sappy.Action.Callback,
                normal: SmallButton.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className,
                    style: Props.attributes.style,
                    context: Props.context,
                    type: Props.buttonType,
                    icon: selectedOption.icon,
                    label: selectedOption.label),
                disabled: SmallButton.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className,
                    style: Props.attributes.style,
                    context: Props.context,
                    type: Props.buttonType,
                    icon: selectedOption.icon,
                    label: selectedOption.label,
                    disabled: Props.disabled),
                open: SmallButton.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className,
                    style: Props.attributes.style,
                    context: Props.context,
                    type: Props.buttonType,
                    icon: selectedOption.icon,
                    label: selectedOption.label,
                    defaultVisualState: SmallButton.VisualState.Pressed),
                onOpen: SappyProps.OnOpen);
        }

        [SapTarget]
        private void Action(int index)
        {
            if (Props.index == index && !Props.emptyPlaceholder)
            {
                index = -1;
            }

            RishAction(index);
        }
    }

    [RishValueType]
    public struct SmallDropdownProps
    {
        [Expand]
        public VisualAttributes attributes;
        [Expand]
        public VisualAttributes menuAttributes;

        public UIContext context;
        public bool disabled;
        public RishString placeholderIcon;
        public RishString placeholderLabel;
        public SmallButton.Type buttonType;
        public SmallDropdown.MenuSide menuSide;
        public RishList<DropdownOption> options;
        public int index;

        public Action<int> action;
        public Action<bool> onOpen;

        public bool emptyPlaceholder => placeholderIcon.IsEmpty && placeholderLabel.IsEmpty;
    }
}