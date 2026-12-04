using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesCombatTab
    {
        public partial class CombatGroup : RishElement<CombatGroupProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                foreach (var id in Props.ids)
                {
                    var name = CombatActionDesc.Get(id).Name;
                    if (!LocalizedSearch.Matches(name, Props.searchString)) continue;

                    children.Add(AbilitiesModal.AbilityItem.Create(
                        searchString: Props.searchString,
                        desc: new AbilityDesc { type = AbilityTypeEnum.CombatAction, targetId = id }));
                }

                return children.Count > 0 ? AbilitiesModal.Group.Create(
                    title: Props.title,
                    children: children) : Element.Null;
            }
        }

        [RishValueType]
        public struct CombatGroupProps
        {
            public RishString title;
            public RishList<int> ids;
            public RishString searchString;
        }
    }
}