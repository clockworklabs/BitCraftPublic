using System;
using RishUI;
using Roots;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class Modal
    {
        private partial class Header : RishElement<HeaderProps>
        {
            protected override Element Render()
            {
                var buttons = Props.editableTitle || Props.dropdownOptions.Count > 0 || !Props.hyperlink.IsEmpty
                    ? StopPointerDownPropagation.Create(
                        content: HStack.Create(
                            gap: 1,
                            children: new Children
                            {
                                Props.hexTile.HasValue
                                    ? SmallButton.Create(
                                        action: Sappy.OpenMap,
                                        icon: BasicIcons.Pin,
                                        context: UIContext.HUD)
                                    : Element.Null,
                                Props.hyperlink.IsEmpty
                                    ? Element.Null
                                    : SmallButton.Create(
                                        action: Sappy.CopyHyperlink,
                                        icon: BasicIcons.Link,
                                        context: UIContext.HUD),
                                Props.editableTitle
                                    ? SmallButton.Create(
                                        action: SappyProps.EditTitleAction,
                                        icon: BasicIcons.Pencil,
                                        context: UIContext.HUD,
                                        disabled: !Props.canEditTitle)
                                    : Element.Null,
                                Props.dropdownOptions.Count > 0
                                    ? HeaderDropdown.Create(options: Props.dropdownOptions,
                                        action: SappyProps.OnDropdown)
                                    : Element.Null
                            }))
                    : Element.Null;
                return WindowHeader.Create(
                    content: Image.Create(
                        className: new ClassName
                        {
                            "modal-header",
                            "text-paper",
                            "text-middle-center",
                            Props.disabled ? "alpha-50" : string.Empty
                        },
                        children: new Children
                        {
                            !Props.icon.IsEmpty
                                ? Image.Create(
                                    spriteAddress: "UI/modal-icon-container",
                                    className: new ClassName
                                    {
                                        "modal-icon",
                                        "tint-indigo",
                                        "position-absolute",
                                        "top-0",
                                        "left-50",
                                        "translate-middle",
                                        "align-items-center",
                                        "justify-content-center"
                                    },
                                    children: new Children
                                    {
                                        Image.Create(
                                            spriteAddress: "UI/modal-icon-pattern",
                                            className: new ClassName
                                            {
                                                "modal-icon-pattern", "position-absolute", "tint-paper"
                                            }),
                                        Icon.Create(size: 5, symbol: Props.icon)
                                    })
                                : Element.Null,
                            HStack.Create(
                                className: new ClassName
                                {
                                    "align-items-start",
                                    "align-self-center",
                                    "mt-4",
                                    "mx-6"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    buttons.IsValid
                                        ? Div.Create(className: "hidden", children: buttons)
                                        : Element.Null,
                                    VStack.Create(
                                        gap: 1,
                                        children: new Children
                                        {
                                            Props.subtitle.IsEmpty
                                                ? Element.Null
                                                : H5.Create(
                                                    className: new ClassName
                                                    {
                                                        "text-nowrap",
                                                        "text-ellipsis"
                                                    },
                                                    text: Props.subtitle),
                                            VStack.Create(
                                                children: new Children
                                                {
                                                    Props.title.IsEmpty
                                                        ? Element.Null
                                                        : H3.Create(
                                                            className: new ClassName
                                                            {
                                                                "title",
                                                                "text-nowrap",
                                                                "text-ellipsis"
                                                            },
                                                            text: Props.title),
                                                    RTL.Create(
                                                        className: "tint-paper",
                                                        customColor: true,
                                                        size: RTL.Size.S300,
                                                        details: 4)
                                                })
                                        }),
                                    buttons,
                                }),
                        }));
            }

            [SapTarget]
            private void OpenMap()
            {
                if (!Props.hexTile.HasValue) return;
                CameraController.Instance.GoToMap(Props.hexTile.Value.CenterTile);
            }
            
            [SapTarget]
            private void CopyHyperlink() => Hyperlinks.CopyHyperlink(Props.hyperlink);
        }

        [RishValueType]
        public struct HeaderProps
        {
            public bool disabled;
            public RishString title;
            public RishString subtitle;
            public RishString icon;
            public bool editableTitle;
            public bool canEditTitle;
            public RishString hyperlink;
            public LargeHexTile? hexTile;
            public RishList<DropdownOption> dropdownOptions;

            public Action editTitleAction;
            public Action<int> onDropdown;
        }
    }
}