using RishUI;
using RishUI.MemoryManagement;
using Roots;


namespace BitCraft.UI.Randy.Playground
{
    public partial class Playground
    {
        [RequiresManagedContext]
        private static Tab TabsTab => new Tab
        {
            title = "Tabs",
            modalContent = TabsPlayground.Create()
        };

        private partial class TabsPlayground : RishElement
        {
            protected override Element Render()
            {
                return LargeTabsPlayground.Create(tabs: new RishList<LargeTabTitle>
                {
                    new LargeTabTitle { icon = SimplifiedIcons.Buildings, label = "Buildings" },
                    new LargeTabTitle { icon = SimplifiedIcons.Cargo, label = "Cargo" },
                    new LargeTabTitle { icon = SimplifiedIcons.Compendium, label = "Compendium" },
                    new LargeTabTitle { icon = SimplifiedIcons.Construction, label = "Construction" }
                });
            }
        }

        public partial class LargeTabsPlayground : RishElement<LargeTabsPlaygroundProps>
        {
            protected override Element Render()
            {
                var tabs = new RishList<LargeTab>();
                for (int i = 0, n = Props.tabs.Count; i < n; i++)
                {
                    var tabTitle = Props.tabs[i];
                    tabs.Add(new LargeTab
                    {
                        label = tabTitle.label,
                        icon = tabTitle.icon,
                        content = SmallTabsPlayground.Create(
                            key: (ulong)i,
                            tabs: new RishList<SmallTabTitle>
                            {
                                "Tab 1",
                                "Tab 2",
                                "Tab 3",
                                "Tab 4",
                                "Tab 5",
                                "Tab 6",
                                "Tab 7",
                            })
                    });
                }
                
                return LargeTabsAutoNavigator.Create(
                    className: new ClassName
                    {
                        "flex-grow-1",
                        "pointer-detection"
                    },
                    tabs: tabs);
            }
        }
        [RishValueType]
        public struct LargeTabsPlaygroundProps
        {
            public RishList<LargeTabTitle> tabs;
        }

        public partial class SmallTabsPlayground : RishElement<SmallTabsPlaygroundProps>
        {
            protected override Element Render()
            {
                var tabs = new RishList<SmallTab>();
                for (int i = 0, n = Props.tabs.Count; i < n; i++)
                {
                    var tabTitle = Props.tabs[i];
                    tabs.Add(new SmallTab
                    {
                        title = tabTitle.label,
                        content = H3.Create(text: tabTitle.label)
                    });
                }

                return SmallTabsAutoNavigator.Create(className: "flex-grow-1", tabs: tabs, gap: 2);
            }
        }
        [RishValueType]
        public struct SmallTabsPlaygroundProps
        {
            public RishList<SmallTabTitle> tabs;
        }
    }
}