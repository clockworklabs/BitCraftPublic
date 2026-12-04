using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabsAutoNavigator : RishElement<LargeTabsAutoNavigatorProps>
    {
        protected override Element Render()
        {
            if (Props.tabs.Count <= 0)
            {
                return Element.Null;
            }

            var titles = new RishList<LargeTabTitle>();
            foreach (var tab in Props.tabs)
            {
                titles.Add(tab.title);
            }

            var screens = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                screens.Add(LargeTabsNavigator.Screen.Create(
                    attributes: Props.attributes,
                    // gap: Props.gap,
                    index: i,
                    tabs: titles,
                    expandedTabs: Props.expandedTabs,
                    minWidth: Props.minTabsWidth,
                    maxWidth: Props.maxTabsWidth,
                    content: Props.tabs[i].content));
            }

            return AutoTabNavigator.Create(
                initialIndex: Props.initialIndex,
                screens: screens);
        }
    }

    [RishValueType]
    public struct LargeTabsAutoNavigatorProps
    {
        [Expand]
        public VisualAttributes attributes;
        // public Spacer gap;
        public bool expandedTabs;
        public float? minTabsWidth;
        public float? maxTabsWidth;
        public RishList<LargeTab> tabs;
        public int initialIndex;
    }
}