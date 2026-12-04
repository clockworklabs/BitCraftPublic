using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallTabsAutoNavigator : RishElement<SmallTabsAutoNavigatorProps>
    {
        protected override Element Render()
        {
            if (Props.tabs.Count <= 0)
            {
                return Element.Null;
            }

            var titles = new RishList<SmallTabTitle>();
            foreach (var tab in Props.tabs)
            {
                titles.Add(new SmallTabTitle
                {
                    label = tab.title,
                    pip = tab.pip
                });
            }

            var screens = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                screens.Add(SmallTabsNavigator.Screen.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    gap: Props.gap,
                    hiddenTabs: Props.hiddenTabs,
                    index: i,
                    tabs: titles,
                    content: Props.tabs[i].content));
            }

            return AutoTabNavigator.Create(
                initialIndex: Props.initialIndex,
                screens: screens);
        }
    }

    [RishValueType]
    public struct SmallTab
    {
        public string title;
        public int? pip;
        public string icon;
        public Element content;
    }

    [RishValueType]
    public struct SmallTabsAutoNavigatorProps
    {
        [Expand]
        public VisualAttributes attributes;
        public UIContext context;
        public Spacer gap;
        public RishList<SmallTab> tabs;
        public bool hiddenTabs;
        public int initialIndex;
    }
}