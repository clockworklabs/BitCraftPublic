using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class BuildingPlantingTab : RishElement<BuildingPlantingTabProps, BuildingPlantingTabState>, IMountingListener, IPropsListener
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= ResourcePlacementRecipeDesc.Enumerator.Select(r => r.Id).ToList();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate += OnKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeResourceState.OnUpdate -= OnKnowledgeUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupRecipes();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var recipes = GetRecipes();
            if (recipes.IsValid && recipes.Count > 0)
            {
                var entries = new Children();
                foreach (var recipeId in GetRecipes())
                {
                    entries.Add(Entry.Create(recipeId: recipeId));
                }

                return HScrollView.Create(className: "building-entries", gap: 1, children: entries);
            }

            var filtering = Props.filtering;
            var filtered = filtering.tierFilter >= 0 || filtering.filter != BuildingHUD.Filter.NoFilter || !filtering.nameFilter.IsEmpty;

            return H5.Create(
                className: new ClassName
                {
                    "flex-grow-1",
                    "text-middle-center",
                    "themed",
                    "text-azure--5"
                },
                text: filtered
                    ? "No recipe suffice the filters applied"
                    : "No recipes discovered yet");
        }

        private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeResourceState oldValue, KnowledgeResourceState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            SetupRecipes();
        }

        private void SetupRecipes()
        {
            using (ManagedContext.New())
            {
                SetRecipes(GetRecipes());
            }
        }

        [RequiresManagedContext]
        private RishList<int> GetRecipes()
        {
            var filteredRecipes = FilterRecipes(AllRecipes);
            SortRecipes(ref filteredRecipes);

            return filteredRecipes;
        }

        [RequiresManagedContext]
        private RishList<int> FilterRecipes(List<int> allRecipes)
        {
            if (allRecipes is not { Count: > 0 })
            {
                return RishList<int>.Null;
            }

            var filtering = Props.filtering;

            var tierFilter = filtering.tierFilter + 1;

            var filteredRecipes = new RishList<int>();
            foreach (var recipeId in allRecipes)
            {
                if (!ResourcePlacementRecipeDesc.TryGet(recipeId, out var recipe) || !Discovery.DiscoveredResourcePlacement(recipeId))
                {
                    continue;
                }

                var resource = recipe.Resource;
                if (resource == null)
                {
                    continue;
                }

                if (tierFilter > 0 && resource.Tier != tierFilter)
                {
                    continue;
                }

                if (filtering.filter == BuildingHUD.Filter.Unacquired && Discovery.AcquiredResource(resource.Id))
                {
                    continue;
                }

                if (!LocalizedSearch.Matches(resource.Name, filtering.nameFilter))
                {
                    continue;
                }

                filteredRecipes.Add(recipeId);
            }

            return filteredRecipes;
        }

        [RequiresManagedContext]
        private void SortRecipes(ref RishList<int> recipes)
        {
            var filtering = Props.filtering;

            switch (filtering.sort)
            {
                case BuildingHUD.SortType.Alphabetical:
                    recipes.Sort((a, b) =>
                    {
                        var aResource = ResourcePlacementRecipeDesc.Get(a).Resource;
                        var bResource = ResourcePlacementRecipeDesc.Get(b).Resource;

                        return string.Compare(aResource.Name, bResource.Name, StringComparison.Ordinal);
                    });
                    break;
                case BuildingHUD.SortType.Tier:
                    recipes.Sort((a, b) =>
                    {
                        var aResource = ResourcePlacementRecipeDesc.Get(a).Resource;
                        var bResource = ResourcePlacementRecipeDesc.Get(b).Resource;

                        return bResource.Tier.CompareTo(aResource.Tier);
                    });
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private partial class Entry : RishElement<EntryProps, EntryState>, IMountingListener
        {
            private bool Selected => Props.recipeId == State.selectedRecipeId;

            void IMountingListener.ElementDidMount()
            {
                ConstructionController.OnConstruction += SetSelectedRecipeId;
            }
            void IMountingListener.ElementWillUnmount()
            {
                ConstructionController.OnConstruction -= SetSelectedRecipeId;
            }

            protected override Element Render()
            {
                var resourceId = ResourcePlacementRecipeDesc.Get(Props.recipeId).Resource.Id;
                return ResourceConcept.Create(
                    id: resourceId,
                    selectable: true,
                    selected: Selected,
                    tooltipAnchor: TooltipAnchor.Bottom,
                    action: OnAction);
            }

            private void OnAction()
            {
                if (Selected)
                {
                    ConstructionController.CancelConstruction();
                }
                else
                {
                    var recipe = ResourcePlacementRecipeDesc.Get(Props.recipeId);
                    ConstructionController.StartConstruction(Player.Local.SmallHexTileCoordinates.Neighbor(HexDirection.Ne), recipe);
                }
            }
        }
        [RishValueType]
        internal struct EntryProps
        {
            public int recipeId;
        }
        [RishValueType]
        internal struct EntryState
        {
            public int selectedRecipeId;

            [Default]
            private static EntryState Default => new()
            {
                selectedRecipeId = ConstructionController.RecipeId
            };
        }
    }

    [RishValueType]
    public struct BuildingPlantingTabProps
    {
        public BuildingFiltering filtering;
    }

    [RishValueType]
    public struct BuildingPlantingTabState
    {
        public RishList<int> recipes;
    }
}