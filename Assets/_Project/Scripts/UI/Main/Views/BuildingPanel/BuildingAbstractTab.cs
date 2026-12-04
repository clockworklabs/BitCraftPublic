using RishUI;
using Roots;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class BuildingAbstractTab : RishElement<BuildingAbstractTabProps>
    {
        protected override Element Render()
        {
            var constructionTabs = new RishList<CustomSmallTabTitle>();
            var individualTabs = new RishList<CustomSmallTabTitle>();
            var tabIndex = 0;
            for (int i = 0, n = (int)BuildingHUD.Tabs.Count; i < n; i++)
            {
                var title = new CustomSmallTabTitle
                {
                    index = tabIndex++,
                    label = BuildingHUD.GetTabName(i)
                };

                if (BuildingHUD.IsConstructionTab(i))
                {
                    constructionTabs.Add(title);
                }
                else
                {
                    if ((BuildingHUD.Tabs)i == BuildingHUD.Tabs.Claim)
                    {
                        // Only show claim tab if player is standing on a claim and they have permissions to expand
                        var claimState = ClaimState.GetClaimDescOnTile(Player.Local.SmallHexTileCoordinates);
                        var member = claimState?.GetMemberEntry(Player.LocalEntityId);
                        if (claimState == null || !(member?.CoOwnerPermission ?? false))
                        {
                            continue;
                        }
                    }
                    if ((BuildingHUD.Tabs)i == BuildingHUD.Tabs.Paving)
                    {
                        // Only show paving on Overworld
                        if (Player.Local.Dimension != Dimensions.OVERWORLD)
                        {
                            continue;
                        }
                    }
                    individualTabs.Add(title);
                }
            }

            var tabs = new Children
            {
               Div.Create(className: "flex-grow-1", children: CustomSmallTabs.Create(index: Props.index, tabs: constructionTabs))
            };
            foreach (var tab in individualTabs)
            {
                tabs.Add(Div.Create(className: "building-dropdown", children: CustomSmallTabs.Create(index: Props.index, tabs: tab)));
            }

            return VStack.Create(gap: 2, children: new Children
            {
                HStack.Create(className: "align-items-center", gap: 1, children: tabs),
                Props.content
            });
        }
    }

    [RishValueType]
    public struct BuildingAbstractTabProps
    {
        public int index;
        public Element content;
    }
}