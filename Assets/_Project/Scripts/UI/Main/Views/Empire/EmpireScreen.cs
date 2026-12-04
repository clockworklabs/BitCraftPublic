using BitCraft.Global;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        public partial class EmpireScreen : RishElement<EmpireScreenProps>
        {
            protected override Element Render()
            {
                var titles = new RishList<SmallTabTitle>();
                for (int i = 0, n = (int)Tab.Count; i < n; i++)
                {
                    var tab = (Tab)i;
                    if (tab == Tab.Blacklist &&
                        (!EmpirePlayerDataState.TryGet(Player.LocalEntityId, out var empirePlayerDataState) ||
                         !empirePlayerDataState.HasPermission(EmpirePermission.ManageBlacklist)))
                    {
                        continue;
                    }

                    titles.Add(tab.GetTitle());
                }

                return VStack.Create(
                    className: "empire-modal",
                    gap: 4,
                    children: new Children
                    {
                        SmallTabs.Create(
                            index: (int)Props.tab,
                            tabs: titles),
                        Props.content
                    });
            }
        }

        [RishValueType]
        public struct EmpireScreenProps
        {
            public Tab tab;
            public Element content;
        }
    }
}