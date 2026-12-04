using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class BuildingPillarShapingTab : RishElement<BuildingPillarShapingTabProps, BuildingPillarShapingTabState>, IMountingListener, IPropsListener
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= PillarShapingDesc.Enumerator.Select(r => r.Id).ToList();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgePillarShapingState.OnUpdate += OnPillarShapingKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgePillarShapingState.OnUpdate -= OnPillarShapingKnowledgeUpdate;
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
                foreach (var PillarShapingId in GetRecipes())
                {
                    entries.Add(Entry.Create(id: PillarShapingId));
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

        private void OnPillarShapingKnowledgeUpdate(EventContext dbEvent, KnowledgePillarShapingState oldValue, KnowledgePillarShapingState newValue)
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
                if (!PillarShapingDesc.TryGet(recipeId, out var PillarShaping) || !Discovery.DiscoveredPillarShaping(recipeId))
                {
                    continue;
                }

                if (tierFilter > 0 && PillarShaping.Tier != tierFilter)
                {
                    continue;
                }

                if (filtering.filter == BuildingHUD.Filter.Unacquired && Discovery.DiscoveredPillarShaping(PillarShaping.Id))
                {
                    continue;
                }

                if (!LocalizedSearch.Matches(PillarShaping.Name, filtering.nameFilter))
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
                        var aPillarShaping = PillarShapingDesc.Get(a);
                        var bPillarShaping = PillarShapingDesc.Get(b);

                        return string.Compare(aPillarShaping.Name, bPillarShaping.Name, StringComparison.Ordinal);
                    });
                    break;
                case BuildingHUD.SortType.Tier:
                    recipes.Sort((a, b) =>
                    {
                        var aPillarShaping = PillarShapingDesc.Get(a);
                        var bPillarShaping = PillarShapingDesc.Get(b);

                        return bPillarShaping.Tier.CompareTo(aPillarShaping.Tier);
                    });
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private partial class Entry : RishElement<EntryProps, EntryState>, IMountingListener
        {
            private bool Selected => Props.id == State.selectedId;

            void IMountingListener.ElementDidMount()
            {
                PlayerActionController.Shared.OnPillarShaping += SetSelectedId;
            }
            void IMountingListener.ElementWillUnmount()
            {
                PlayerActionController.Shared.OnPillarShaping -= SetSelectedId;
            }

            protected override Element Render() => PillarShapingConcept.Create(
                id: Props.id,
                selectable: true,
                selected: Selected,
                tooltipAnchor: TooltipAnchor.Bottom,
                action: OnAction);

            private void OnAction()
            {
                if (Selected)
                {
                    PlayerActionController.Shared.StopPillarShaping();
                }
                else
                {
                    PlayerActionController.Shared.StartPillarShaping(Props.id);
                }
            }
        }
        [RishValueType]
        internal struct EntryProps
        {
            public int id;
        }
        [RishValueType]
        internal struct EntryState
        {
            public int selectedId;

            [Default]
            private static EntryState Default => new()
            {
                selectedId = PlayerActionController.Shared.PavementId
            };
        }
    }

    [RishValueType]
    public struct BuildingPillarShapingTabProps
    {
        public BuildingFiltering filtering;
    }
    [RishValueType]
    public struct BuildingPillarShapingTabState
    {
        public RishList<int> recipes;
    }
}