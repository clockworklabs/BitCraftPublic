using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceSellTab
    {
        public partial class Listings : RishElement<ListingsProps, ListingsState>, IMountingListener, IPropsListener<ListingsProps>
        {
            private static HashSet<ulong> InventoriesIds { get; } = new();
            private static List<ulong> InventoriesIdsList { get; } = new();
            private static Dictionary<int, int> ItemsInventory { get; } = new();
            private static Dictionary<int, int> CargosInventory { get; } = new();
            private static Dictionary<int, int> ItemsOrders { get; } = new();
            private static Dictionary<int, int> CargosOrders { get; } = new();

            private bool ShowUnavailable => Props.searchData.showUnavailable ?? Props.searchData.defaultShowValue;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderUpdate;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;

                InventoriesIds.Clear();
                InventoriesIdsList.Clear();
                ItemsInventory.Clear();
                CargosInventory.Clear();
                ItemsOrders.Clear();
                CargosOrders.Clear();
            }

            void IPropsListener<ListingsProps>.PropsDidChange(ListingsProps? prev)
            {
                if (!prev.HasValue || prev.Value.claimEntityId != Props.claimEntityId)
                {
                    InventoriesIds.Clear();
                    InventoriesIdsList.Clear();
                    InventoriesIdsList.AddRange(InventoryState.GetNearbyPlayerInventories(Player.Local, BuildingState.Get(Props.buildingEntityId)).Select(s => s.EntityId));
                    foreach (var inventoryId in InventoriesIdsList)
                    {
                        InventoriesIds.Add(inventoryId);
                    }
                    Setup();
                }
                else if (!RishUtils.SmartCompare(prev.Value.searchData, Props.searchData))
                {
                    SetupChildren();
                }
            }
            void IPropsListener<ListingsProps>.PropsWillChange() { }

            protected override Element Render() => MarketplaceModal.ListingsTable.Create(
                className: "flex-grow-1",
                tab: MarketplaceModal.Tabs.Sell,
                children: State.children);

            private void Setup()
            {
                ItemsInventory.Clear();
                CargosInventory.Clear();
                ItemsOrders.Clear();
                CargosOrders.Clear();
                foreach (var inventoryEntityId in InventoriesIdsList)
                {
                    if (InventoryState.TryGet(inventoryEntityId, out var inventoryState))
                    {
                        AddInventory(inventoryState);
                    }
                }
                foreach (var order in SpacetimeService.conn.Db.BuyOrderState.Iter())
                {
                    AddOrder((ItemType)order.ItemType, order.ItemId, false);
                }

                SetupChildren();
            }

            private void SetupChildren()
            {
                using (ManagedContext.New())
                {
                    var children = new Children();
                    var searchData = Props.searchData;

                    foreach (var description in MarketplaceModal.Descriptions)
                    {
                        if (searchData.tier > 0 && description.tier != searchData.tier) continue;
                        int stock;
                        switch (description.type)
                        {
                            case ItemType.Item:
                                if (!MarketplaceModal.CanCreateListing(description.type, description.id) && !ItemsOrders.ContainsKey(description.id)) continue;
                                if (!ItemsInventory.TryGetValue(description.id, out stock) &&
                                    (!ShowUnavailable || !ItemsOrders.ContainsKey(description.id))) continue;
                                break;
                            case ItemType.Cargo:
                                if (!MarketplaceModal.CanCreateListing(description.type, description.id) && !CargosOrders.ContainsKey(description.id)) continue;
                                if (!CargosInventory.TryGetValue(description.id, out stock) &&
                                    (!ShowUnavailable || !CargosOrders.ContainsKey(description.id))) continue;
                                break;
                            default:
                                throw new ArgumentOutOfRangeException();
                        }

                        var sourceName = description.type == ItemType.Item
                            ? ItemDesc.Get(description.id)?.Name
                            : CargoDesc.Get(description.id)?.Name;
                        if (!LocalizedSearch.Matches(sourceName, searchData.search)) continue;

                        children.Add(Listing.Create(
                            key: (ulong)description.id,
                            claimEntityId: Props.claimEntityId,
                            itemId: description.id,
                            itemType: description.type,
                            stock: stock,
                            action: Inspect));
                    }

                    SetChildren(children);
                }
            }

            private void Inspect(ItemType itemType, int itemId)
            {
                using (ManagedContext.New())
                {
                    Inspect(Inspection.Create(
                        buildingEntityId: Props.buildingEntityId,
                        claimEntityId: Props.claimEntityId,
                        inventories: InventoriesIdsList,
                        itemType: itemType,
                        itemId: itemId,
                        goBackAction: ClearInspection));
                }
            }
            private void ClearInspection() => Inspect(Element.Null);
            private void Inspect(Element element) => Props.onInspection?.Invoke(element);

            private void OnBuyOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                AddOrder((ItemType)newValue.ItemType, newValue.ItemId, ShowUnavailable);
            }
            private void OnBuyOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                RemoveOrder((ItemType)oldValue.ItemType, oldValue.ItemId, ShowUnavailable);
            }
            private void OnBuyOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId) return;

                RemoveOrder((ItemType)oldValue.ItemType, oldValue.ItemId, false);
                AddOrder((ItemType)newValue.ItemType, newValue.ItemId, false);

                if (ShowUnavailable)
                {
                    SetupChildren();
                }
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (!InventoriesIds.Contains(newValue.EntityId)) return;

                RemoveInventory(oldValue);
                AddInventory(newValue);

                SetupChildren();
            }

            private static void AddInventory(InventoryState state)
            {
                if (state == null) return;

                foreach (var pocket in state.Pockets)
                {
                    var contents = pocket.Contents;
                    if (contents == null) continue;

                    AddInventory(contents.ItemType, contents.ItemId, contents.Quantity);
                }
            }
            private static void AddInventory(ItemType type, int id, int quantity)
            {
                if (id <= 0 || quantity <= 0) return;

                switch (type)
                {
                    case ItemType.Item:
                        if (!ItemsInventory.TryGetValue(id, out var currentItemCount))
                        {
                            ItemsInventory.Add(id, quantity);
                        }
                        else
                        {
                            ItemsInventory[id] = currentItemCount + quantity;
                        }
                        break;
                    case ItemType.Cargo:
                        if (!CargosInventory.TryGetValue(id, out var currentCargoCount))
                        {
                            CargosInventory.Add(id, quantity);
                        }
                        else
                        {
                            CargosInventory[id] = currentCargoCount + quantity;
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }
            }

            private static void RemoveInventory(InventoryState state)
            {
                if (state == null) return;

                foreach (var pocket in state.Pockets)
                {
                    var contents = pocket.Contents;
                    if (contents == null) continue;

                    RemoveInventory(contents.ItemType, contents.ItemId, contents.Quantity);
                }
            }
            private static void RemoveInventory(ItemType type, int id, int quantity)
            {
                if (id <= 0 || quantity <= 0) return;

                switch (type)
                {
                    case ItemType.Item:
                        if (ItemsInventory.TryGetValue(id, out var currentItemCount))
                        {
                            if (currentItemCount <= quantity)
                            {
                                ItemsInventory.Remove(id);
                            }
                            else
                            {
                                ItemsInventory[id] = currentItemCount - quantity;
                            }
                        }
                        break;
                    case ItemType.Cargo:
                        if (CargosInventory.TryGetValue(id, out var currentCargoCount))
                        {
                            if (currentCargoCount <= quantity)
                            {
                                CargosInventory.Remove(id);
                            }
                            else
                            {
                                CargosInventory[id] = currentCargoCount - quantity;
                            }
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }
            }

            private void AddOrder(ItemType type, int id, bool setupChildren)
            {
                var dirty = false;
                switch (type)
                {
                    case ItemType.Item:
                        if (!ItemsOrders.TryGetValue(id, out var currentItemCount))
                        {
                            ItemsOrders.Add(id, 1);
                            dirty = true;
                        }
                        else
                        {
                            ItemsOrders[id] = currentItemCount + 1;
                        }
                        break;
                    case ItemType.Cargo:
                        if (!CargosOrders.TryGetValue(id, out var currentCargoCount))
                        {
                            CargosOrders.Add(id, 1);
                            dirty = true;
                        }
                        else
                        {
                            CargosOrders[id] = currentCargoCount + 1;
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }

                if (dirty && setupChildren)
                {
                    SetupChildren();
                }
            }
            private void RemoveOrder(ItemType type, int id, bool setupChildren)
            {
                var dirty = false;
                switch (type)
                {
                    case ItemType.Item:
                        if (ItemsOrders.TryGetValue(id, out var currentItemCount))
                        {
                            if (currentItemCount <= 1)
                            {
                                ItemsOrders.Remove(id);
                                dirty = true;
                            }
                            else
                            {
                                ItemsOrders[id] = currentItemCount - 1;
                            }
                        }
                        break;
                    case ItemType.Cargo:
                        if (CargosOrders.TryGetValue(id, out var currentCargoCount))
                        {
                            if (currentCargoCount <= 1)
                            {
                                CargosOrders.Remove(id);
                                dirty = true;
                            }
                            else
                            {
                                CargosOrders[id] = currentCargoCount - 1;
                            }
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException(nameof(type), type, null);
                }

                if (dirty && setupChildren)
                {
                    SetupChildren();
                }
            }
        }

        [RishValueType]
        public struct ListingsProps
        {
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public MarketplaceModal.SearchData searchData;

            [IgnoreComparison]
            public Action<Element> onInspection;
        }

        [RishValueType]
        public struct ListingsState
        {
            public Children children;
        }
    }
}
