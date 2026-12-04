using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ShopInventoryView : RishElement<ShopInventoryProps, ShopInventoryViewState>
    {
        public enum Tabs
        {
            Items,
            Cargos,
            Count
        }

        public enum ItemTags
        {
            All,
            Clothing,
            Collectible,
            CraftingResource,
            ConstructionResource,
            Equipment,
            Food,
            KnowledgeScroll,
            Tool,
            Weapon,
            Count,
        }

        public enum CargoTags
        {
            All,
            BuildingRepairs,
            CraftingResource,
            ConstructionResource,
            Count,
        }

        public enum OrderBy
        {
            Default,
            TierAscending,
            TierDescending,
            AZ,
            ZA,
            Count,
        }

        protected override Element Render()
        {
            RefreshInventory();

            var tabs = new RishList<SmallTab>();
            for (int i = 0, n = (int)Tabs.Count; i < n; i++)
            {
                var tab = (Tabs)i;

                var tabContent = Div.Create(
                    children: new Children
                    {
                        VStack.Create(
                            gap: 2,
                            className: "p-2",
                            children: new Children
                            {
                                //search
                                TextInput.Create(
                                    context: UIContext.Modal,
                                    updateOnEveryKeystroke: true,
                                    value: State.searchText,
                                    displayValue: "Search",
                                    displayValueIsPlaceholder: true,
                                    onChange: SetSearchText),
                                //filters
                                HStack.Create(
                                    className: "align-items-center",
                                    gap:2,
                                    children: new Children
                                    {
                                        Div.Create(
                                            className: "flex-basis-50",
                                            children: Dropdown.Create(
                                                placeholder:"Tags",
                                                index: tab == Tabs.Items ? State.itemTagsDropdownIndex : State.cargoTagsDropdownIndex,
                                                options: tab == Tabs.Items ? CreateItemTagsDropdownOptions() : CreateCargoTagsDropdownOptions(),
                                                action: index => UpdateTags(index, tab))),
                                        Div.Create(
                                            className: "flex-basis-50",
                                            children: Dropdown.Create(
                                                placeholder:"Order By",
                                                index: State.orderByDropdownIndex,
                                                options: CreateOrderByDropdownOptions(),
                                                action: SetOrderByDropdownIndex))
                                    }),
                                
                                //inventory
                                CreateInventoryGrid(tab)
                            }),
                        CreateButtons(tab),
                    });

                tabs.Add(new SmallTab
                {
                    title = GetTabName(i),
                    content = tabContent,
                });
            }

            return SmallTabsAutoNavigator.Create(className: "shop-selector-overlay", tabs: tabs);
        }

        private void RefreshInventory()
        {
            //refresh items and cargo
            RefreshItems();
            RefreshCargo();
        }

        private void SetSearchText(string v) => SetSearchText((RishString)v);

        [RequiresManagedContext]
        private RishList<DropdownOption> CreateItemTagsDropdownOptions()
        {
            var options = new RishList<DropdownOption>();
            for (int i = 0; i < (int)ItemTags.Count; i++)
            {
                options.Add(new DropdownOption() { label = GetItemTagName(i) });
            }

            return options;
        }

        [RequiresManagedContext]
        private RishList<DropdownOption> CreateCargoTagsDropdownOptions()
        {
            var options = new RishList<DropdownOption>();
            for (int i = 0; i < (int)CargoTags.Count; i++)
            {
                options.Add(new DropdownOption() { label = GetCargoTagName(i) });
            }

            return options;
        }

        [RequiresManagedContext]
        private RishList<DropdownOption> CreateOrderByDropdownOptions()
        {
            var options = new RishList<DropdownOption>();
            for (int i = 0; i < (int)OrderBy.Count; i++)
            {
                options.Add(new DropdownOption() { label = GetOrderByName(i) });
            }

            return options;
        }

        public static string GetItemTagName(int index) => GetItemTagName((ItemTags)index);
        public static string GetItemTagName(ItemTags itemTag) => itemTag switch
        {
            ItemTags.All => "All",
            ItemTags.Clothing => "Clothing",
            ItemTags.Collectible => "Collectible",
            ItemTags.Food => "Food",
            ItemTags.Equipment => "Equipment",
            ItemTags.KnowledgeScroll => "Knowledge Scroll",
            ItemTags.CraftingResource => "Crafting",
            ItemTags.ConstructionResource => "Construction",
            ItemTags.Tool => "Tool",
            ItemTags.Weapon => "Weapon",
            _ => throw new ArgumentOutOfRangeException(nameof(itemTag), itemTag, null)
        };

        public static string GetCargoTagName(int index) => GetCargoTagName((CargoTags)index);
        public static string GetCargoTagName(CargoTags cargoTag) => cargoTag switch
        {
            CargoTags.All => "All",
            CargoTags.BuildingRepairs => "Building Repairs",
            CargoTags.CraftingResource => "Crafting",
            CargoTags.ConstructionResource => "Construction",
            _ => throw new ArgumentOutOfRangeException(nameof(cargoTag), cargoTag, null)
        };

        public static string GetOrderByName(int index) => GetOrderByName((OrderBy)index);
        public static string GetOrderByName(OrderBy tag) => tag switch
        {
            OrderBy.Default => "Default",
            OrderBy.TierAscending => "Tier Ascending",
            OrderBy.TierDescending => "Tier Descending",
            OrderBy.AZ => "A - Z",
            OrderBy.ZA => "Z - A",
            _ => throw new ArgumentOutOfRangeException(nameof(tag), tag, null)
        };

        [RequiresManagedContext]
        private Element CreateInventoryGrid(Tabs tab)
        {
            //create grid
            return GridScrollView.Create(
                className: new ClassName
                {
                    tab == Tabs.Items
                        ? "shop-items-grid"
                        : "shop-cargos-grid",
                    "align-self-center"
                },
                gap: 2,
                elementsPerRow: tab == Tabs.Items ? 8 : 4,
                children: tab == Tabs.Items ? State.items : State.cargos);
        }

        private void RefreshItems()
        {
            using (ManagedContext.New())
            {
                var items = new Children();
                //always add coin first
                if ((ItemTags)State.itemTagsDropdownIndex == ItemTags.All && (OrderBy)State.orderByDropdownIndex == OrderBy.Default)
                {
                    var coinItem = ItemDesc.Get(1);
                    var coinItemElement = ShopModalCommon.CreateItemElement(
                        new ItemStack { ItemId = coinItem.Id, Quantity = 1, ItemType = ItemType.Item, }, false,
                        false,
                        true,
                        State.selectedItemId == coinItem.Id,
                        () => SetSelectedItemId(coinItem.Id));
                    items.Add(coinItemElement);
                }

                foreach (var item in OrderedItems())
                {
                    if (item.ItemListId != 0)
                    {
                        continue;
                    }

                    // Skip hex coins, they are getting special treatment
                    if ((ItemTags)State.itemTagsDropdownIndex == ItemTags.All &&
                        (OrderBy)State.orderByDropdownIndex == OrderBy.Default &&
                        item.Id == 1)
                    {
                        continue;
                    }

                    if (!TagIncludesItem(item)) continue;

                    if (!LocalizedSearch.Matches(item.Name, State.searchText))
                    {
                        continue;
                    }

                    if (!Discovery.DiscoveredItem(item.Id))
                    {
                        continue;
                    }

                    var itemInstance = ShopModalCommon.CreateItemElement(
                        new ItemStack() { ItemId = item.Id, Quantity = 1, ItemType = ItemType.Item, }, false,
                        false,
                        true,
                        State.selectedItemId == item.Id,
                        () => SetSelectedItemId(item.Id));

                    items.Add(itemInstance);
                }

                SetItems(items);
            }
        }

        private void RefreshCargo()
        {

            using (ManagedContext.New())
            {
                var cargos = new Children();
                foreach (var cargo in OrderedCargos())
                {
                    if (!LocalizedSearch.Matches(cargo.Name, State.searchText))
                    {
                        continue;
                    }

                    if (!TagIncludesCargo(cargo)) continue;

                    if (!Discovery.DiscoveredCargo(cargo.Id))
                    {
                        continue;
                    }

                    var itemInstance = ShopModalCommon.CreateItemElement(
                        new ItemStack() { ItemId = cargo.Id, Quantity = 1, ItemType = ItemType.Cargo, }, false,
                        false,
                        true,
                        State.selectedItemId == cargo.Id,
                        () => SetSelectedItemId(cargo.Id));

                    cargos.Add(itemInstance);
                }

                SetCargos(cargos);
            }
        }

        private bool TagIncludesItem(ItemDesc item)
        {
            switch ((ItemTags)State.itemTagsDropdownIndex)
            {
                case ItemTags.Clothing: return SpacetimeService.conn.Db.ClothingDesc.ItemId.Find(item.Id) != null;
                case ItemTags.Collectible: return SpacetimeService.conn.Db.CollectibleDesc.ItemDeedId.Filter(item.Id).Any();
                case ItemTags.Equipment: return EquipmentDesc.IsEquipment(item.Id);
                case ItemTags.Food: return SpacetimeService.conn.Db.FoodDesc.ItemId.Find(item.Id) != null;
                case ItemTags.KnowledgeScroll: return SpacetimeService.conn.Db.KnowledgeScrollDesc.ItemId.Find(item.Id) != null;
                case ItemTags.CraftingResource:
                    return CraftingRecipeDesc.Enumerator.Any(a => a.ConsumedItemStacks.Any(b =>
                        b.ItemType == ItemType.Item &&
                        b.ItemId == item.Id));
                case ItemTags.ConstructionResource:
                    return ConstructionRecipeDesc.Enumerator.Any(a => a.ConsumedItemStacks.Any(b =>
                        b.ItemType == ItemType.Item &&
                        b.ItemId == item.Id));
                // ExtractionRecipeDesc.Enumerator.Any(a => a.ConsumedItemStacks.Any(b =>
                //     b.ItemType == ItemType.Item &&
                //     b.ItemId == item.Id)) ||
                // PavingTileDesc.Enumerator.Any(a => a.ConsumedItemStacks.Any(b =>
                //     b.ItemType == ItemType.Item &&
                //     b.ItemId == item.Id)) || 
                // ResourcePlacementRecipeDesc.Enumerator.Any(a => a.ConsumedItemStacks.Any(b =>
                //     b.ItemType == ItemType.Item &&
                //     b.ItemId == item.Id)); 
                case ItemTags.Tool: return ToolDesc.IsTool(item.Id);
                case ItemTags.Weapon: return WeaponDesc.IsWeapon(item.Id);
                case ItemTags.All:
                default: return true;
            }
        }

        private IEnumerable<ItemDesc> OrderedItems()
        {
            switch ((OrderBy)State.orderByDropdownIndex)
            {
                case OrderBy.AZ: return ItemDesc.Enumerator.OrderBy(a => a.Name);
                case OrderBy.ZA: return ItemDesc.Enumerator.OrderByDescending(a => a.Name);
                case OrderBy.TierAscending: return ItemDesc.Enumerator.OrderBy(a => a.Tier);
                case OrderBy.TierDescending: return ItemDesc.Enumerator.OrderByDescending(a => a.Tier);
                case OrderBy.Default:
                default: return ItemDesc.Enumerator;
            }
        }

        private bool TagIncludesCargo(CargoDesc cargo)
        {
            switch ((CargoTags)State.cargoTagsDropdownIndex)
            {
                case CargoTags.BuildingRepairs: return SpacetimeService.conn.Db.BuildingRepairsDesc.Iter().Where(brd => brd.CargoId == cargo.Id) != null;
                case CargoTags.CraftingResource:
                    return CraftingRecipeDesc.Enumerator.Any(a => a.InputCargoId == cargo.Id);
                case CargoTags.ConstructionResource:
                    return ConstructionRecipeDesc.Enumerator.Any(a => a.ConsumedCargoStacks.Any(b =>
                        b.ItemType == ItemType.Cargo &&
                        b.ItemId == cargo.Id));
                // ExtractionRecipeDesc.Enumerator.Any(a => a.CargoId == cargo.Id) ||
                // PavingTileDesc.Enumerator.Any(a => a.InputCargoId == cargo.Id) || 
                // ResourcePlacementRecipeDesc.Enumerator.Any(a => a.ConsumedCargoStacks.Any(b =>
                //     b.ItemType == ItemType.Cargo &&
                //     b.ItemId == cargo.Id)); 
                case CargoTags.All:
                default: return true;
            }
        }

        private IEnumerable<CargoDesc> OrderedCargos()
        {
            switch ((OrderBy)State.orderByDropdownIndex)
            {
                case OrderBy.AZ: return CargoDesc.Enumerator.OrderBy(a => a.Name);
                case OrderBy.ZA: return CargoDesc.Enumerator.OrderByDescending(a => a.Name);
                case OrderBy.TierAscending: return CargoDesc.Enumerator.OrderBy(a => a.Tier);
                case OrderBy.TierDescending: return CargoDesc.Enumerator.OrderByDescending(a => a.Tier);
                case OrderBy.Default:
                default: return CargoDesc.Enumerator;
            }
        }

        private static string GetTabName(int index) => GetTabName((Tabs)index);
        private static string GetTabName(Tabs constructionTab) => constructionTab switch
        {
            Tabs.Items => "Items",
            Tabs.Cargos => "Cargos",
            _ => throw new ArgumentOutOfRangeException(nameof(constructionTab), constructionTab, null)
        };

        [RequiresManagedContext]
        private Element CreateButtons(Tabs tab)
        {
            return VStack.Create(
                gap: 4,
                className: new ClassName
                {
                    "w-100",
                },
                children: HStack.Create(
                    className: "flex-fill",
                    gap: 2,
                    children: new Children
                    {
                        Div.Create(
                            className: "flex-fill",
                            children: SmallButton.Create(
                                    label: "Add",
                                    disabled: State.selectedItemId == 0,
                                    action: ()=>OnAdd(tab))),

                        Div.Create(
                            className: "flex-fill",
                            children: SmallButton.Create(
                                    label: "Cancel",
                                    action: Props.cancelAction))
                    }));
        }

        private void UpdateTags(int dropdownIndex, Tabs tab)
        {
            if (tab == Tabs.Items)
            {
                SetItemTagsDropdownIndex(dropdownIndex);
            }
            else
            {
                SetCargoTagsDropdownIndex(dropdownIndex);
            }
        }

        private void OnAdd(Tabs tab)
        {
            var itemId = State.selectedItemId;
            if (tab == Tabs.Items &&
                ItemDesc.TryGet(itemId, out _))
            {
                Props.addActionItem.Invoke(itemId);
            }
            else if (tab == Tabs.Cargos &&
                    CargoDesc.TryGet(itemId, out _))
            {
                Props.addActionCargo.Invoke(itemId);
            }
        }
    }

    [RishValueType]
    public struct ShopInventoryViewState
    {
        public Children items;
        public Children cargos;
        public int selectedItemId;
        public RishString searchText;
        public int orderByDropdownIndex;
        public int itemTagsDropdownIndex;
        public int cargoTagsDropdownIndex;
    }
}