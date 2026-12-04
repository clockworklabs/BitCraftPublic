using RishUI;
using RishUI.Events;
using Roots;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WorldLabel
    {
        public partial class Content : RishElement<ContentProps, ContentState>
        {
            public Content()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart, EventPhase.AtTargetOnly);
                RegisterCallback<HoverEndEvent>(OnHoverEnd, EventPhase.AtTargetOnly);
            }

            protected override Element Render()
            {
                var children = new Children();
                foreach (var content in State.hovered || Props.collapsedContent.Count <= 0 ? Props.content : Props.collapsedContent)
                {
                    children.Add(HStack.Create(
                        className: new ClassName
                        {
                            "align-items-center",
                            content.grow ? "align-self-stretch" : null,
                            content.green ? "text-green" : null
                        },
                        gap: 1,
                        children: new Children
                        {
                            content.badge.icon.IsEmpty
                                ? Element.Null
                                : Square.Create(
                                    className: new ClassName
                                    {
                                        "world-label-badge",
                                        "align-items-center",
                                        "justify-content-center",
                                        content.badge.color != SmallBadge.Color.Transparent ? "text-white" : string.Empty,
                                        content.badge.color switch
                                        {
                                            SmallBadge.Color.Green => "tint-green",
                                            SmallBadge.Color.Yellow => "tint-yellow",
                                            SmallBadge.Color.Red => "tint-red",
                                            SmallBadge.Color.Azure => "tint-azure",
                                            SmallBadge.Color.Transparent => "tint-green--0"
                                        }
                                    },
                                    children: Icon.Create(size: 3, symbol: content.badge.icon)),
                            content.icon.IsEmpty ? Element.Null : Icon.Create(size: 3, symbol: content.icon),
                            content.spriteAddress.IsEmpty ? Element.Null : Image.Create(className: "world-label-sprite", spriteAddress: content.spriteAddress),
                            VStack.Create(
                                className: content.badge.icon.IsEmpty && content.icon.IsEmpty && content.spriteAddress.IsEmpty
                                    ? "align-items-center"
                                    : "world-label-text",
                                gap: 1,
                                children: new Children
                                {
                                    content.title.IsEmpty ? Element.Null : H6.Create(text: content.title),
                                    content.detail1.IsEmpty
                                        ? Element.Null
                                        : P.Create(className: content.greenDetail1 ? "text-green" : "alpha-60", text: content.detail1),
                                    content.detail2.IsEmpty
                                        ? Element.Null
                                        : P.Create(className: content.greenDetail2 ? "text-green" : "alpha-60", text: content.detail2)
                                })
                        }));
                }

                return Div.Create(
                    className: new ClassName
                    {
                        "world-label",
                        Props.collapsedContent.IsValid && Props.content.IsValid ? "pointer-detection" : null
                    },
                    children: new Children
                    {
                        Square.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.color switch
                                {
                                    Color.White => new ClassName { "tint-white--50", "dm-tint-wine--75" },
                                    Color.Paper => new ClassName { "tint-paper--50", "dm-tint-raisin--75" }
                                }
                            },
                            radius: 1),
                        VStack.Create(
                            className: new ClassName
                            {
                                "p-1",
                                "themed",
                                "text-azure",
                                "align-items-center"
                            },
                            gap: 1,
                            children: children)
                    });
            }

            private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);
        }

        [RishValueType]
        public struct ContentProps
        {
            public Color color;
            public RishList<WorldLabelContent> collapsedContent;
            public RishList<WorldLabelContent> content;
        }

        [RishValueType]
        public struct ContentState
        {
            public bool hovered;
        }
    }
}