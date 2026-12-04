using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LargeTabsNavigator : RishElement<LargeTabsNavigatorProps>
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
                screens.Add(Screen.Create(
                    attributes: Props.attributes,
                    index: i,
                    tabs: titles,
                    expandedTabs: Props.expandedTabs,
                    centeredTabs: Props.centeredTabs,
                    minWidth: Props.minTabsWidth,
                    maxWidth: Props.maxTabsWidth,
                    content: Props.tabs[i].content));
            }

            return TabNavigator.Create(
                index: Props.index,
                screens: screens,
                onNavigation: SappyProps.OnNavigation);
        }
    }

    [RishValueType]
    public struct LargeTab
    {
        public RishString icon;
        public RishString label;
        public int? pip;
        public Element content;

        public LargeTabTitle title
        {
            get => new() { icon = icon, label = label, pip = pip };
            set
            {
                icon = value.icon;
                label = value.label;
                pip = value.pip;
            }
        }
    }

    [RishValueType]
    public struct LargeTabsNavigatorProps
    {
        [Expand]
        public VisualAttributes attributes;
        public bool expandedTabs;
        public bool centeredTabs;
        public float? minTabsWidth;
        public float? maxTabsWidth;
        public RishList<LargeTab> tabs;
        public int index;

        public Action<int> onNavigation;
    }
}