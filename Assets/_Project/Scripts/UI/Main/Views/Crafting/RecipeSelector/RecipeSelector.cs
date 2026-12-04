using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class CraftingModal
    {
        public partial class RecipeSelector : RishElement<CraftingRecipeSelectorProps, CraftingRecipeSelectorState>, IMountingListener, IPropsListener<CraftingRecipeSelectorProps>
        {
            public enum Filter { NoFilter, Craftable, Unacquired }

            private TweenAnimationId<float> _timerId;

            private List<int> AllRecipesForBuilding { get; } = new();
            private List<Entry> Items { get; } = new();
            private List<Entry> Cargos { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                // TODO: Detect a lock expired for a craft in progress (find all active crafts for this building and find the next expiring lock and create a timer for it) 
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += OnKnowledgeUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert += ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete += ProgressiveActionState_OnDelete;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnKnowledgeUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
                SpacetimeService.conn.Db.ProgressiveActionState.OnInsert -= ProgressiveActionState_OnInsert;
                SpacetimeService.conn.Db.ProgressiveActionState.OnDelete -= ProgressiveActionState_OnDelete;

                AllRecipesForBuilding.Clear();
                Items.Clear();
                Cargos.Clear();
            }

            void IPropsListener<CraftingRecipeSelectorProps>.PropsDidChange(CraftingRecipeSelectorProps? prev)
            {
                _timerId.Stop();

                if (!prev.HasValue)
                {
                    SetFilter(UserPrefs.NewCraftFilter.Value);
                }

                Init();
            }
            void IPropsListener<CraftingRecipeSelectorProps>.PropsWillChange()
            {
                _timerId.Stop();
            }

            protected override Element Render()
            {
                var searchAndFilter = VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        TextInput.Create(
                            value: State.nameFilter,
                            updateOnEveryKeystroke: true,
                            onChange: Sappy.SetNameFilter),
                        HStack.Create(className: "align-items-center", gap: 2, children: new Children
                        {
                            Div.Create(
                                key: 1,
                                className: "flex-basis-50",
                                children: Dropdown.Create(
                                    index: (int)State.filter,
                                    options: new RishList<DropdownOption> { "No Filter", "Craftable", "Unacquired" },
                                    action: Sappy.SetFilter)),
                            Div.Create(
                                key: 2,
                                className: "flex-basis-50",
                                children: Dropdown.Create(
                                    placeholder: "Tier",
                                    index: State.tierFilter,
                                    options: new RishList<DropdownOption>
                                    {
                                        TierFormat.LongName(1),
                                        TierFormat.LongName(2),
                                        TierFormat.LongName(3),
                                        TierFormat.LongName(4),
                                        TierFormat.LongName(5),
                                        TierFormat.LongName(6)
                                    },
                                    action: Sappy.SetTierFilter))
                        })
                    });

                var items = new Children();
                foreach (var item in State.items)
                {
                    items.Add(EntryButton.Create(
                        key: (ulong)item.id,
                        id: item.id,
                        recipeId: item.recipeId,
                        craftable: item.craftable,
                        selected: Props.selectedRecipeId == item.recipeId,
                        action: SappyProps.OnSelection));
                }

                var cargos = new Children();
                foreach (var cargo in State.cargos)
                {
                    cargos.Add(EntryButton.Create(
                        key: (ulong)cargo.id,
                        id: cargo.id,
                        cargo: true,
                        recipeId: cargo.recipeId,
                        craftable: cargo.craftable,
                        selected: Props.selectedRecipeId == cargo.recipeId,
                        action: SappyProps.OnSelection));
                }

                return ComplexContainer.Create(
                    className: "recipe-selector",
                    borderDetails: 4,
                    content: VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "p-5",
                            "mr-n1"
                        },
                        children: new Children
                        {
                            searchAndFilter,
                            EntitiesScrollView.Create(
                                className: "recipes-list",
                                gap: 1,
                                small: items,
                                smallPerRow: 6,
                                smallTitle: "Items",
                                large: cargos,
                                largePerRow: 3,
                                largeTitle: "Cargo")
                        }));
            }

            private void OnKnowledgeUpdate(EventContext dbEvent, KnowledgeCraftState oldValue, KnowledgeCraftState newValue)
            {
                if (newValue.EntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupOutputs();
            }

            private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId)
                {
                    return;
                }

                SetupOutputs();
            }

            private void ProgressiveActionState_OnDelete(EventContext dbEvent, ProgressiveActionState deletedValue)
            {
                if (deletedValue.BuildingEntityId != Props.entityId)
                {
                    return;
                }
                SetupOutputs();
            }

            private void ProgressiveActionState_OnInsert(EventContext dbEvent, ProgressiveActionState insertedValue)
            {
                if (insertedValue.BuildingEntityId != Props.entityId)
                {
                    return;
                }
                SetupOutputs();
            }
            private void SetupNextLockExpiration()
            {
                var activeCrafts = SpacetimeService.conn.Db.ProgressiveActionState.BuildingEntityId.Filter(Props.entityId).Where(p => p.GetStatus() == ProgressiveActionStatus.Active);
                if (activeCrafts.Count() > 0)
                {
                    var expiration = activeCrafts.Min(p => p.LockExpiration);
                    var remainingLockDuration = ((ulong)expiration.MicrosecondsSinceUnixEpoch - (ulong)ServerTime.CurrentTime * 1000) / 1000000f;
                    SetRemainingLockDuration(remainingLockDuration);
                    _timerId = DoMotion.Tween(GetRemainingLockDuration, SetRemainingLockDuration, 0, remainingLockDuration, Ease.Linear).OnComplete(SetupOutputs);
                }
            }

            private float GetRemainingLockDuration() => State.remainingLockDuration;

            private void Init()
            {
                AllRecipesForBuilding.Clear();
                if (!BuildingState.TryGet(Props.entityId, out var building))
                {
                    return;
                }

                SetupNextLockExpiration();

                foreach (var recipe in CraftingRecipeDesc.Enumerator)
                {
                    var buildingRequirement = recipe?.BuildingRequirement;
                    if (buildingRequirement == null)
                    {
                        continue;
                    }

                    if (buildingRequirement.BuildingType != Props.functionType)
                    {
                        continue;
                    }

                    if (!RecipeUtils.MeetsBuildingRequirement(buildingRequirement, building))
                    {
                        continue;
                    }

                    AllRecipesForBuilding.Add(recipe.Id);
                }

                SetupOutputs();
            }

            private bool LocalPlayerMeetsRequiredKnowledges(CraftingRecipeDesc recipe)
            {
                if (recipe.RequiredKnowledges.Count > 0)
                {
                    // Need one of the required knowledges to enable
                    if (recipe.RequiredKnowledges.FirstOrDefault(knowledgeId => Discovery.AcquiredSecondaryKnowledge(knowledgeId)) == 0)
                    {
                        return false;
                    }
                }
                return true;
            }

            private bool LocalPlayerMeetsBlockingKnowledges(CraftingRecipeDesc recipe)
            {
                if (recipe.BlockingKnowledges.Count > 0)
                {
                    // Need all of the required knowledges to disable
                    if (recipe.BlockingKnowledges.All(knowledgeId => Discovery.AcquiredSecondaryKnowledge(knowledgeId)))
                    {
                        return false;
                    }
                }
                return true;
            }

            private void SetupOutputs()
            {
                var building = BuildingState.Get(Props.entityId);

                Items.Clear();
                Cargos.Clear();
                foreach (var recipeId in AllRecipesForBuilding)
                {
                    if (!Discovery.DiscoveredCrafting(recipeId) || !CraftingRecipeDesc.TryGet(recipeId, out var recipe))
                    {
                        continue;
                    }

                    if (recipe.HideWithBlockingKnowledges && !LocalPlayerMeetsBlockingKnowledges(recipe))
                    {
                        continue;
                    }

                    if (recipe.HideWithoutRequiredKnowledge && !LocalPlayerMeetsRequiredKnowledges(recipe))
                    {
                        continue;
                    }

                    var craftable = RecipeUtils.CanBeCrafted(recipe, Player.Local, building, 1, false);

                    foreach (var crafted in recipe.CraftedItemStacks)
                    {
                        var id = crafted.ItemId;
                        switch (crafted.ItemType)
                        {
                            case ItemType.Item:
                                if (ItemDesc.TryGet(id, out var item))
                                {
                                    Items.Add(new Entry
                                    {
                                        id = id,
                                        name = item.Name,
                                        tier = item.Tier,
                                        recipeId = recipe.Id,
                                        craftable = craftable,
                                        acquired = Discovery.AcquiredItem(id)
                                    });
                                }

                                break;
                            case ItemType.Cargo:
                                if (CargoDesc.TryGet(id, out var cargo))
                                {
                                    Cargos.Add(new Entry
                                    {
                                        id = id,
                                        name = cargo.Name,
                                        tier = cargo.Tier,
                                        recipeId = recipe.Id,
                                        craftable = craftable,
                                        acquired = Discovery.AcquiredCargo(id)
                                    });
                                }

                                break;
                            default: throw new ArgumentOutOfRangeException();
                        }
                    }
                }

                Items.Sort();
                Cargos.Sort();

                SetupFilteredEntries();
            }

            private void SetupFilteredEntries()
            {
                using (ManagedContext.New())
                {
                    SetItems(FilterEntries(Items));
                    SetCargos(FilterEntries(Cargos));
                }
            }

            [SapTarget]
            private void SetNameFilter(string v)
            {
                SetNameFilter((RishString)v);

                SetupFilteredEntries();
            }

            [SapTarget]
            private void SetFilter(int v)
            {
                SetFilter((Filter)v);

                SetupFilteredEntries();
            }

            [SapTarget]
            private void SetTierFilter(int v)
            {
                RishSetTierFilter(v);

                SetupFilteredEntries();
            }

            [RequiresManagedContext]
            private RishList<Entry> FilterEntries(List<Entry> entries)
            {
                if (entries.Count <= 0)
                {
                    return RishList<Entry>.Null;
                }

                var tierFilter = State.tierFilter + 1;

                var filtered = new RishList<Entry>();
                foreach (var entry in entries)
                {
                    if (tierFilter > 0 && entry.tier != tierFilter)
                    {
                        continue;
                    }

                    switch (State.filter)
                    {
                        case Filter.Craftable:
                            if (!entry.craftable)
                            {
                                continue;
                            }

                            break;
                        case Filter.Unacquired:
                            if (entry.acquired)
                            {
                                continue;
                            }

                            break;
                    }

                    if (!LocalizedSearch.Matches(entry.name, State.nameFilter))
                    {
                        continue;
                    }

                    filtered.Add(entry);
                }

                return filtered;
            }
        }

        [RishValueType]
        public struct CraftingRecipeSelectorProps
        {
            public ulong entityId;
            public int functionType;
            public int inventoryIndex;

            public int selectedRecipeId;

            public Action<int> onSelection;
        }

        public struct Entry : IComparable<Entry>
        {
            public int id;
            public RishString name;
            public int tier;
            public int recipeId;
            public bool craftable;
            public bool acquired;

            int IComparable<Entry>.CompareTo(Entry other)
            {
                var tierComparison = other.tier.CompareTo(tier);
                return tierComparison != 0
                    ? tierComparison
                    : id.CompareTo(other.id);
            }
        }

        [RishValueType]
        public struct CraftingRecipeSelectorState
        {
            public RishString nameFilter;
            public RecipeSelector.Filter filter;
            public int tierFilter;
            public float remainingLockDuration;

            public RishList<Entry> items;
            public RishList<Entry> cargos;

            [Default]
            private static CraftingRecipeSelectorState Default => new()
            {
                tierFilter = -1
            };
        }
    }
}