using RishUI;
using Roots;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class AbstractDropdown
    {
        private partial class OptionContent : RishElement<OptionContentProps>
        {
            protected override Element Render() => Square.Create(
                className: new ClassName
                {
                    "dropdown-option",
                    "px-3",
                    "themed",
                    Props.option.disabled
                        ? new ClassName { "text-azure--2", "tint-azure--0" }
                        : Props.state == Option.InputState.Pressed
                            ? new ClassName { "text-azure", "tint-azure--2" }
                            : Props.state == Option.InputState.Hovered
                                ? new ClassName { "text-paper", "tint-azure" }
                                : new ClassName { "text-azure", "tint-azure--0" },
                    "justify-content-center",
                    "pointer-detection"
                },
                radius: 1,
                children: VStack.Create(gap: 1, children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "justify-content-between",
                            "align-items-center"
                        },
                        reversed: true,
                        children: new Children
                        {
                            Props.option.subnavigation || !Props.option.metadata.IsEmpty || !Props.option.tag.IsEmpty
                                ? HStack.Create(
                                    gap: 2,
                                    className: "align-items-center",
                                    children: new Children
                                    {
                                        Props.option.tag.IsEmpty
                                            ? Element.Null
                                            : Square.Create(
                                                radius: 1,
                                                className: new ClassName
                                                {
                                                    "dropdown-option-tag",
                                                    "align-items-center",
                                                    "justify-content-center",
                                                    "px-2",
                                                    "tint-gold",
                                                    "text-wine"
                                                },
                                                children: H5.Create(text: Props.option.tag)),
                                        Props.option.metadata.IsEmpty
                                            ? Element.Null
                                            : P.Create(
                                                className: new ClassName
                                                {
                                                    "alpha-70",
                                                    "text-right"
                                                },
                                                text: Props.option.metadata),
                                        Props.option.subnavigation
                                            ? Icon.Create(size: 3, symbol: BasicIcons.ChevronRight)
                                            : Element.Null
                                    })
                                : Element.Null,
                            Div.Create(
                                className: "flex-grow-1",
                                children: BadgeLabel.Create(
                                    className: "dropdown-label",
                                    badge: Props.option.icon,
                                    label: Props.option.label,
                                    bold: !Props.option.description.IsEmpty,
                                    skipI18N: Props.option.skipI18n,
                                    ellipsis: true,
                                    ellipsisPosition: Props.ellipsisPosition))
                        }),
                    Props.option.description.IsEmpty
                        ? Element.Null
                        : P.Create(
                            className: "dropdown-option-description",
                            mini: true,
                            text: Props.option.description,
                            skipI18N: Props.option.skipI18n)
                }));
        }
        [RishValueType]
        public struct OptionContentProps
        {
            public Option.InputState state;
            public DropdownOption option;
            public TextOverflowPosition ellipsisPosition;
        }
    }
}