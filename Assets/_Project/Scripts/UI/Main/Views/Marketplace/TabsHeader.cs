using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class TabsHeader : RishElement<TabsHeaderProps>
        {
            protected override Element Render()
            {
                var tabs = new RishList<CustomSmallTabTitle>();
                for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                {
                    var tab = (Tabs)i;
                    tabs.Add(tab switch
                    {
                        Tabs.Buy => new CustomSmallTabTitle
                        {
                            index = i,
                            label = "Buy"
                        },
                        Tabs.Sell => new CustomSmallTabTitle
                        {
                            index = i,
                            label = "Sell"
                        },
                        Tabs.Orders => new CustomSmallTabTitle
                        {
                            index = i,
                            label = "Orders",
                            pip = Props.claimableCount > 0 ? Props.claimableCount : null
                        }
                    });
                }

                return HStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        Div.Create(className: "flex-grow-1", children: CustomSmallTabs.Create(index: Props.index, tabs: tabs)),
                        Wallet.Create()
                    });
            }
        }

        [RishValueType]
        public struct TabsHeaderProps
        {
            public int index;
            public int claimableCount;
        }
    }
}