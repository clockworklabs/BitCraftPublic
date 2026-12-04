using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Dropdown
    {
        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render()
            {
                var label = BadgeLabel.Create(className: "dropdown-label", badge: Props.option.icon, label: Props.option.label);
                var chevron = SmallButton.Create(icon: Props.open ? BasicIcons.ChevronUp : BasicIcons.ChevronDown, disabled: Props.state == InputState.Disabled);
                var border = Square.Create(radius: 2, outline: true, className: new ClassName
                {
                    "absolute-fill",
                    "themed",
                    Props.state switch
                    {
                        InputState.Pressed => "tint-azure",
                        InputState.Hovered => "tint-azure--5",
                        _ => "tint-azure--2"
                    },
                    "pointer-detection"
                });

                return Div.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className + new ClassName
                    {
                        "input",
                        "themed",
                        Props.state == InputState.Disabled || Props.isPlaceholder ? "text-azure--2" : "text-azure",
                        "justify-content-center"
                    },
                    style: Props.attributes.style,
                    children: new Children
                    {
                        HStack.Create(className: new ClassName
                        {
                            "align-items-center",
                            "flex-grow-1"
                        }, children: new Children
                        {
                            Div.Create(className: "flex-grow-1", children: label),
                            chevron
                        }),
                        border
                    });
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;
            public InputState state;
            public DropdownOption option;
            public bool isPlaceholder;
            public bool open;
        }
    }
}