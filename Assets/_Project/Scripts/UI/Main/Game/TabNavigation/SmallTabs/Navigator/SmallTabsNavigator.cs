using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallTabsNavigator : RishElement<SmallTabsNavigatorProps>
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
                    pip = tab.pip,
                    icon = tab.icon
                });
            }

            var screens = new Children();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                screens.Add(Screen.Create(
                    attributes: Props.attributes,
                    context: Props.context,
                    gap: Props.gap,
                    hiddenTabs: Props.hiddenTabs,
                    index: i,
                    tabs: titles,
                    content: Props.tabs[i].content));
            }

            return TabNavigator.Create(
                index: Props.index,
                screens: screens,
                onNavigation: SappyProps.OnNavigation);
        }
    }

    [RishValueType]
    public struct SmallTabsNavigatorProps
    {
        [Expand]
        public VisualAttributes attributes;
        public UIContext context;
        public Spacer gap;
        public RishList<SmallTab> tabs;
        public bool hiddenTabs;
        public int index;

        public Action<int> onNavigation;
    }
}