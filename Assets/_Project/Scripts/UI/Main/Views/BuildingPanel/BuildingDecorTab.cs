using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingDecorTab : RishElement<BuildingDecorTabProps>
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Where(r => r.Building.HasCategory(BuildingCategory.Ornamental)).Select(r => r.Id).ToList();

        protected override Element Render() => BuildingConstructionTab.Create(
            allRecipes: AllRecipes,
            filtering: Props.filtering);
    }

    [RishValueType]
    public struct BuildingDecorTabProps
    {
        public BuildingFiltering filtering;
    }
}