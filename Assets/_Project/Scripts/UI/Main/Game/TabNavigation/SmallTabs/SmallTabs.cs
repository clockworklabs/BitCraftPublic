using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SmallTabs : RishElement<SmallTabsProps>
    {
        protected override Element Render()
        {
            var tabs = new RishList<CustomSmallTabTitle>();
            for (int i = 0, n = Props.tabs.Count; i < n; i++)
            {
                var tab = Props.tabs[i];
                tabs.Add(new CustomSmallTabTitle
                {
                    index = i,
                    label = tab.label,
                    pip = tab.pip,
                    icon = tab.icon
                });
            }

            return CustomSmallTabs.Create(
                context: Props.context,
                index: Props.index,
                tabs: tabs,
                hidden: Props.hidden);
        }
    }

    [RishValueType]
    public struct SmallTabsProps
    {
        public UIContext context;

        public int index;
        public RishList<SmallTabTitle> tabs;
        public bool hidden;
    }

    [RishValueType]
    public struct SmallTabTitle
    {
        public string label;
        public int? pip;
        public string icon;

        public static implicit operator SmallTabTitle(string title) => new() { label = title };
    }
}