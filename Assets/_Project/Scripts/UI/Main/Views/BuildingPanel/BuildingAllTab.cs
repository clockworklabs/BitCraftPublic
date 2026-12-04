using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingAllTab : RishElement<BuildingAllTabProps>
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Select(r => r.Id).ToList();

        protected override Element Render() => BuildingConstructionTab.Create(
            allRecipes: AllRecipes,
            filtering: Props.filtering);
    }

    [RishValueType]
    public struct BuildingAllTabProps
    {
        public BuildingFiltering filtering;
    }
}