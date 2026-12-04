using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingInteriorsTab : RishElement<BuildingInteriorsTabProps>
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Where(recipe => BuildingPortalDesc.Enumerator.Any(interior => interior.BuildingId == recipe.BuildingDescriptionId)).Select(r => r.Id).ToList();

        protected override Element Render() => BuildingConstructionTab.Create(
            allRecipes: AllRecipes,
            filtering: Props.filtering);
    }

    [RishValueType]
    public struct BuildingInteriorsTabProps
    {
        public BuildingFiltering filtering;
    }
}