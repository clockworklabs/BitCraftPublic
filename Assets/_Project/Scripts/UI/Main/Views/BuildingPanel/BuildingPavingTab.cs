using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class BuildingPavingTab : RishElement<BuildingPavingTabProps, BuildingPavingTabState>, IMountingListener, IPropsListener
    {
        private static List<int> _allRecipes;
        private static List<int> AllRecipes => _allRecipes ??= PavingTileDesc.Enumerator.Select(r => r.Id).ToList();

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgePavingState.OnUpdate += OnPavingKnowledgeUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgePavingState.OnUpdate -= OnPavingKnowledgeUpdate;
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
                foreach (var pavingId in GetRecipes())
                {
                    entries.Add(Entry.Create(id: pavingId));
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

        private void OnPavingKnowledgeUpdate(EventContext dbEvent, KnowledgePavingState oldValue, KnowledgePavingState newValue)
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
                if (!PavingTileDesc.TryGet(recipeId, out var paving) || !Discovery.DiscoveredPaving(recipeId))
                {
                    continue;
                }

                if (tierFilter > 0 && paving.Tier != tierFilter)
                {
                    continue;
                }

                if (filtering.filter == BuildingHUD.Filter.Unacquired && Discovery.DiscoveredPaving(paving.Id))
                {
                    continue;
                }

                if (!LocalizedSearch.Matches(paving.Name, filtering.nameFilter))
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
                        var aPaving = PavingTileDesc.Get(a);
                        var bPaving = PavingTileDesc.Get(b);

                        return string.Compare(aPaving.Name, bPaving.Name, StringComparison.Ordinal);
                    });
                    break;
                case BuildingHUD.SortType.Tier:
                    recipes.Sort((a, b) =>
                    {
                        var aPaving = PavingTileDesc.Get(a);
                        var bPaving = PavingTileDesc.Get(b);

                        return bPaving.Tier.CompareTo(aPaving.Tier);
                    });
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private partial class Entry : RishElement<EntryProps, EntryState>, IMountingListener, IPropsListener
        {
            private bool Selected => Props.id == State.selectedId;

            void IMountingListener.ElementDidMount()
            {
                PlayerActionController.Shared.OnPaving += SetSelectedId;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                PlayerActionController.Shared.OnPaving -= SetSelectedId;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(InventoryState.GetByOwner(Player.LocalEntityId, Player.MainInventoryIndex));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => PavingInstance.Create(
                id: Props.id,
                quantity: State.maxCount,
                disabled: State.maxCount <= 0,
                selectable: State.maxCount > 0,
                selected: Selected,
                tooltipAnchor: TooltipAnchor.Bottom,
                action: OnAction);

            private void OnAction()
            {
                if (Selected)
                {
                    PlayerActionController.Shared.StopPaving();
                }
                else
                {
                    PlayerActionController.Shared.StartPaving(Props.id);
                }
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldRow, InventoryState newRow)
            {
                if (newRow.OwnerEntityId != Player.LocalEntityId || newRow.InventoryIndex != Player.MainInventoryIndex) return;

                Setup(newRow);
            }

            private void Setup(InventoryState state)
            {
                var pavingDesc = PavingTileDesc.Get(Props.id);
                var stacks = pavingDesc.ConsumedItemStacks;
                int maxCount;
                if (stacks.Count > 0)
                {
                    maxCount = int.MaxValue;
                    foreach (var stack in stacks)
                    {
                        var quantity = state.QuantityOf(stack.ItemType, stack.ItemId);
                        var count = quantity / stack.Quantity;
                        maxCount = Mathf.Min(maxCount, count);
                    }
                }
                else
                {
                    maxCount = 0;
                }

                SetMaxCount(maxCount);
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
            public int maxCount;

            [Default]
            private static EntryState Default => new()
            {
                selectedId = PlayerActionController.Shared.PavementId
            };
        }
    }

    [RishValueType]
    public struct BuildingPavingTabProps
    {
        public BuildingFiltering filtering;
    }
    [RishValueType]
    public struct BuildingPavingTabState
    {
        public RishList<int> recipes;
    }
}