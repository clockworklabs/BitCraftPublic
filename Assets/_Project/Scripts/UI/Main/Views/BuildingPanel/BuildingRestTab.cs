using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingRestTab : RishElement<BuildingRestTabProps>
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Where(r => r.Building.HasCategory(BuildingCategory.Bed)).Select(r => r.Id).ToList();

        protected override Element Render() => BuildingConstructionTab.Create(
            allRecipes: AllRecipes,
            filtering: Props.filtering);
    }

    [RishValueType]
    public struct BuildingRestTabProps
    {
        public BuildingFiltering filtering;
    }
}