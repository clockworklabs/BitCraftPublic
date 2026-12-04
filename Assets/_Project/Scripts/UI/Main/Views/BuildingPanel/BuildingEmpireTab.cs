using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class BuildingEmpireTab : RishElement<BuildingEmpireTabProps>
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Where(r => r.Building.BuildPermission == BuildingInteractionLevel.Empire).Select(r => r.Id).ToList();

        protected override Element Render() => BuildingConstructionTab.Create(
            allRecipes: AllRecipes,
            filtering: Props.filtering);
    }

    [RishValueType]
    public struct BuildingEmpireTabProps
    {
        public BuildingFiltering filtering;
    }
}