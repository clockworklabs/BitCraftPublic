using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class BuildingConstructionTab : RishElement<BuildingConstructionTabProps, BuildingConstructionTabState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate += OnBuildingKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeBuildingState.OnUpdate -= OnBuildingKnowledgeUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetupRecipes();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var extraContent = Props.extraContent.IsValid;

            var contentClassName = extraContent ? "building-entries-xl" : "building-entries";

            Element content;
            var recipes = GetRecipes();
            if (recipes.IsValid && recipes.Count > 0)
            {
                var entries = new Children();
                foreach (var recipeId in GetRecipes())
                {
                    entries.Add(Entry.Create(recipeId: recipeId));
                }

                content = HScrollView.Create(className: contentClassName, gap: 1, children: entries);
            }
            else
            {
                var filtering = Props.filtering;
                var filtered = filtering.tierFilter >= 0 || filtering.filter != BuildingHUD.Filter.NoFilter || !filtering.nameFilter.IsEmpty;

                content = Div.Create(
                    className: contentClassName,
                    children: H5.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "text-middle-center",
                            "themed",
                            "text-azure--5"
                        },
                        text: filtered
                            ? "No recipe suffice the filters applied"
                            : "No recipes discovered yet"));
            }

            if (extraContent)
            {
                return Div.Create(children: new Children
                {
                    content,
                    Props.extraContent
                });
            }

            return content;
        }

        private void OnBuildingKnowledgeUpdate(EventContext dbEvent, KnowledgeBuildingState oldValue, KnowledgeBuildingState newValue)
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
            var recipes = FilterRecipes(Props.allRecipes);
            SortRecipes(ref recipes);

            return recipes;
        }

        [RequiresManagedContext]
        private RishList<int> FilterRecipes(RishList<int> recipes)
        {
            if (recipes.Count <= 0)
            {
                return RishList<int>.Null;
            }

            var placeBuildingCheat = false;
#if !BITCRAFT_PRODUCTION
            placeBuildingCheat = CheatModes.PlaceBuilding;
#endif

            var filtering = Props.filtering;

            var tierFilter = filtering.tierFilter + 1;

            var filteredRecipes = new RishList<int>();

            // Merge all claim techs known by claims the player is part of
            var knownTechs = new HashSet<int>();
            var knownTechArrays = ClaimState.Enumerator
                .Where(c => c.Members.Any(m => m.PlayerEntityId == Player.LocalEntityId))
                .Select(c => SpacetimeService.conn.Db.ClaimTechState.EntityId.Find(c.EntityId).Learned);
            foreach (var kta in knownTechArrays)
            {
                foreach (var id in kta)
                {
                    knownTechs.Add(id);
                }
            }

            foreach (var recipeId in recipes)
            {
                if (!ConstructionRecipeDesc.TryGet(recipeId, out var recipe) || !Discovery.DiscoveredConstruction(recipeId))
                {
                    continue;
                }

                var building = recipe.Building;
                if (building == null)
                {
                    continue;
                }

                if (building.BuildPermission == BuildingInteractionLevel.Empire)
                {
                    // Empire buildings require the player to be part of an empire
                    var playerRank = SpacetimeService.global.Db.EmpirePlayerDataState.EntityId.Find(Player.LocalEntityId);
                    if (playerRank == null)
                    {
                        continue;
                    }
                }

                if (!placeBuildingCheat && recipe.RequiredClaimTechIds.Count > 0)
                {
                    bool known = true;
                    foreach (var id in recipe.RequiredClaimTechIds)
                    {
                        if (!knownTechs.Contains(id))
                        {
                            known = false;
                            break;
                        }
                    }

                    if (!known)
                    {
                        continue;
                    }
                }

                if (tierFilter > 0 && building.Level != tierFilter)
                {
                    continue;
                }

                if (filtering.filter == BuildingHUD.Filter.Unacquired && Discovery.DiscoveredBuilding(building.Id))
                {
                    continue;
                }

                if (!LocalizedSearch.Matches(building.Name, filtering.nameFilter))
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
            if (recipes.Count <= 0)
            {
                return;
            }

            var filtering = Props.filtering;

            switch (filtering.sort)
            {
                case BuildingHUD.SortType.Alphabetical:
                    recipes.Sort((a, b) =>
                    {
                        var aBuilding = ConstructionRecipeDesc.Get(a).Building;
                        var bBuilding = ConstructionRecipeDesc.Get(b).Building;

                        return string.Compare(aBuilding.Name, bBuilding.Name, StringComparison.Ordinal);
                    });
                    break;
                case BuildingHUD.SortType.Tier:
                    recipes.Sort((a, b) =>
                    {
                        var aBuilding = ConstructionRecipeDesc.Get(a).Building;
                        var bBuilding = ConstructionRecipeDesc.Get(b).Building;

                        return bBuilding.Level.CompareTo(aBuilding.Level);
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
                var buildingId = ConstructionRecipeDesc.Get(Props.recipeId).Building.Id;
                return BuildingConcept.Create(
                    id: buildingId,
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
                    var recipe = ConstructionRecipeDesc.Get(Props.recipeId);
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
                selectedRecipeId = PlayerActionController.Shared.PavementId
            };
        }
    }

    [RishValueType]
    public struct BuildingConstructionTabProps
    {
        public RishList<int> allRecipes;
        public Element extraContent;
        public BuildingFiltering filtering;
    }
    [RishValueType]
    public struct BuildingConstructionTabState
    {
        public RishList<int> recipes;
        public int professionFilters;
    }
}