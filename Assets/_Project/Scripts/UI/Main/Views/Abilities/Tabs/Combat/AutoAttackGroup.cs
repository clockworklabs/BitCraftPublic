using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesCombatTab
    {
        public partial class AutoAttackGroup : RishElement<AutoAttackGroupProps>
        {
            protected override Element Render() => LocalizedSearch.Matches("Auto Attack", Props.searchString)
                ? AbilitiesModal.Group.Create(
                title: "Auto Attack",
                children: AbilitiesModal.AbilityItem.Create(searchString: Props.searchString, desc: new AbilityDesc { type = AbilityTypeEnum.AutoAttack }))
                : Element.Null;
        }

        [RishValueType]
        public struct AutoAttackGroupProps
        {
            public RishString searchString;
        }
    }
}