using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabsNavigator
    {
        public partial class Screen : RishElement<ScreenProps>
        {
            protected override Element Render() => HStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + "justify-content-end",
                style: Props.attributes.style,
                reversed: true,
                children: new Children
                {
                    Div.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "pl-3"
                        },
                        children: Props.content),
                    LargeTabs.Create(
                        index: Props.index,
                        tabs: Props.tabs,
                        centered: Props.centeredTabs,
                        expanded: Props.expandedTabs,
                        minWidth: Props.minWidth,
                        maxWidth: Props.maxWidth)
                });
        }

        [RishValueType]
        public struct ScreenProps
        {
            public VisualAttributes attributes;

            public bool expandedTabs;
            public float? minWidth;
            public float? maxWidth;
            public bool centeredTabs;

            public int index;
            public RishList<LargeTabTitle> tabs;
            public Element content;
        }
    }
}