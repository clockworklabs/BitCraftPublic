using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallTabsNavigator
    {
        public partial class Screen : RishElement<ScreenProps>
        {
            protected override Element Render() => VStack.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                gap: Props.gap,
                children: new Children
                {
                    SmallTabs.Create(
                        context: Props.context,
                        index: Props.index,
                        tabs: Props.tabs,
                        hidden: Props.hiddenTabs),
                    Props.content
                });
        }

        [RishValueType]
        public struct ScreenProps
        {
            public VisualAttributes attributes;
            public UIContext context;
            public Spacer gap;
            public bool hiddenTabs;

            public int index;
            public RishList<SmallTabTitle> tabs;
            public Element content;
        }
    }
}