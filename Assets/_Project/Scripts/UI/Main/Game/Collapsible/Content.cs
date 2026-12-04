using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class Collapsible
    {
        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "input",
                    "mx-n2"
                },
                children: new Children
                {
                    HStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center",
                            "justify-content-between"
                        },
                        children: new Children
                        {
                            Props.header,
                            SmallButton.Create(
                                context: Props.context,
                                type: Props.context == UIContext.Modal ? SmallButton.Type.Primary : SmallButton.Type.Secondary,
                                icon: Props.isCollapsed ? BasicIcons.ChevronDown : BasicIcons.ChevronUp)
                        }),
                    Square.Create(
                        radius: 2,
                        outline: true,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "pointer-detection",
                            Props.context == UIContext.Modal ? "themed" : string.Empty,
                            Props.state switch
                            {
                                ContentProps.SelectionState.Pressed => Props.context == UIContext.Modal ? "tint-azure" : "tint-white",
                                ContentProps.SelectionState.Hovered => Props.context == UIContext.Modal ? "tint-azure--5" : "tint-white--5",
                                _ => Props.context == UIContext.Modal ? "tint-azure--2" : "tint-white--2"
                            }
                        })
                });
        }

        [RishValueType]
        public struct ContentProps
        {
            public enum SelectionState { Normal, Hovered, Pressed, Disabled }

            public UIContext context;
            public Element header;
            public bool isCollapsed;
            public SelectionState state;
        }
    }
}