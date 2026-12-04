using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class BuildingCraftingTab : RishElement<BuildingCraftingTabProps, BuildingCraftingTabState>, IMountingListener
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ConstructionRecipeDesc.Enumerator.Where(r => r.Building.HasCategory(BuildingCategory.Crafting)).Select(r => r.Id).ToList();

        void IMountingListener.ElementDidMount() => SetupRecipes();
        void IMountingListener.ElementWillUnmount() { }

        protected override Element Render()
        {
            var filterButtons = new Children();
            foreach (var skill in SkillDesc.ProfessionSkills)
            {
                var skillId = skill.Id;
                var flag = 1 << skillId;

                filterButtons.Add(ProfessionFilter.Create(id: skillId, selected: (State.extraFilter & flag) > 0, action: ToggleProfessionFilter));
            }

            var extraFilters = HStack.Create(gap: 2,
                className: new ClassName
                {
                    "profession-filters",
                    "position-absolute",
                    "bottom-0",
                    "left-50",
                    "translate-x",
                    "align-items-center"
                },
                children: filterButtons);

            return BuildingConstructionTab.Create(
                allRecipes: State.recipes,
                extraContent: extraFilters,
                filtering: Props.filtering);
        }

        private void ToggleProfessionFilter(int id)
        {
            var flag = 1 << id;

            SetExtraFilter(State.extraFilter ^ flag);

            SetupRecipes();
        }

        private void SetupRecipes()
        {
            using (ManagedContext.New())
            {
                SetRecipes(FilterRecipes(AllRecipes));
            }
        }

        [RequiresManagedContext]
        private RishList<int> FilterRecipes(RishList<int> recipes)
        {
            if (recipes.Count <= 0)
            {
                return RishList<int>.Null;
            }

            if (State.extraFilter == 0)
            {
                return recipes;
            }

            var filteredRecipes = new RishList<int>();
            foreach (var recipeId in recipes)
            {
                if (!ConstructionRecipeDesc.TryGet(recipeId, out var recipe))
                {
                    continue;
                }

                var building = recipe.Building;
                if (building == null)
                {
                    continue;
                }

                var passFilter = false;
                foreach (var skill in SkillDesc.ProfessionSkills)
                {
                    var skillId = skill.Id;
                    var flag = 1 << skillId;
                    if ((State.extraFilter & flag) == 0)
                    {
                        continue;
                    }
                    if (!building.RelatesToSkill(skillId))
                    {
                        continue;
                    }

                    passFilter = true;
                    break;
                }

                if (passFilter)
                {
                    filteredRecipes.Add(recipeId);
                }
            }

            return filteredRecipes;
        }

        private partial class ProfessionFilter : RishElement<ProfessionFilterProps>
        {
            protected override Element Render()
            {
                if (!SkillDesc.TryGet(Props.id, out var skill))
                {
                    return Element.Null;
                }

                return SmallTile.Create(icon: skill.IconAssetName, selected: Props.selected, action: OnAction);
            }

            private void OnAction() => Props.action?.Invoke(Props.id);
        }
        [RishValueType]
        internal struct ProfessionFilterProps
        {
            public int id;
            public bool selected;

            [IgnoreComparison]
            public Action<int> action;
        }
    }

    [RishValueType]
    public struct BuildingCraftingTabProps
    {
        public BuildingFiltering filtering;
    }

    [RishValueType]
    public struct BuildingCraftingTabState
    {
        public int extraFilter;
        public RishList<int> recipes;
    }
}