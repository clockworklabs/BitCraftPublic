using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class AbstractDropdown : RishElement<AbstractDropdownProps>
    {
        public enum MenuSide { Bottom, Top, Right, Left }

        protected override Element Render()
        {
            var options = new Children();
            for (int i = 0, n = Props.options.Count; i < n; i++)
            {
                var option = Props.options[i];
                option.index ??= i;
                options.Add(Option.Create(
                    key: (ulong)i,
                    selected: Props.index == i,
                    option: option,
                    action: SappyProps.Action));
            }

            return DropdownButton.Create(
                menu: Menu.Create(attributes: Props.menuAttributes, side: Props.menuSide, optionHeight: Props.optionHeight, children: options),
                normal: Props.normal,
                hovered: Props.hovered,
                pressed: Props.pressed,
                disabled: Props.disabled,
                open: Props.open,
                interactable: Props.interactable,
                onOpen: SappyProps.OnOpen);
        }
    }

    [RishValueType]
    public struct DropdownOption
    {
        public RishString icon;
        public RishString label;
        public RishString metadata;
        public int? index;
        public bool disabled;
        public bool subnavigation;
        public bool skipI18n;
        public RishString description;
        public RishString tag;
        public static implicit operator DropdownOption(string label) => new() { label = label };
        public static implicit operator DropdownOption(RishString label) => new() { label = label };
    }

    [RishValueType]
    public struct AbstractDropdownProps
    {
        public AbstractDropdown.MenuSide menuSide;

        [DefaultValue(true)]
        public bool interactable;
        public RishList<DropdownOption> options;
        [Expand]
        public VisualAttributes menuAttributes;
        [DefaultValue(80)]
        public float optionHeight;
        public int index;

        public Element normal;
        public Element hovered;
        public Element pressed;
        public Element disabled;
        public Element open;

        public Action<int> action;
        public Action<bool> onOpen;
    }
}