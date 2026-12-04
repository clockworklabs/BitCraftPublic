using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Modal
    {
        public partial class HeaderDropdown : RishElement<HeaderDropdownProps, HeaderDropdownState>
        {
            protected override Element Render() => Roots.Div.Create(
                className: "dark-mode",
                children: SmallDropdown.Create(
                    className: "ml-1",
                    menuClassName: "modal-header-dropdown",
                    placeholderIcon: State.isOpen ? BasicIcons.ChevronUp : BasicIcons.ChevronDown,
                    index: -1,
                    context: UIContext.HUD,
                    buttonType: SmallButton.Type.Secondary,
                    menuSide: SmallDropdown.MenuSide.Right,
                    options: Props.options,
                    onOpen: SappyState.SetIsOpen,
                    action: SappyProps.Action));
        }

        [RishValueType]
        public struct HeaderDropdownProps
        {
            public RishList<DropdownOption> options;
            public Action<int> action;
        }

        [RishValueType]
        public struct HeaderDropdownState
        {
            public bool isOpen;
        }
    }
}