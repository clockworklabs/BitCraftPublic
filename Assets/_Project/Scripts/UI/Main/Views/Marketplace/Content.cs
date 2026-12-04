using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceModal
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuildingState.OnUpdate += OnBuildingUpdate;
                SpacetimeService.conn.Db.ClosedListingState.OnInsert += OnClosedListingInsert;
                SpacetimeService.conn.Db.ClosedListingState.OnDelete += OnClosedListingDelete;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuildingState.OnUpdate -= OnBuildingUpdate;
                SpacetimeService.conn.Db.ClosedListingState.OnInsert -= OnClosedListingInsert;
                SpacetimeService.conn.Db.ClosedListingState.OnDelete -= OnClosedListingDelete;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(BuildingState.Get(Props.buildingEntityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (State.inspection.IsValid)
                {
                    return Div.Create(
                        className: "flex-grow-1",
                        children: State.inspection);
                }

                var claimableCount = 0;
                foreach (var order in State.closedOrders)
                {
                    if (order.claimEntityId == State.claimEntityId) claimableCount++;
                }

                var screens = new Children();
                for (int i = 0, n = (int)Tabs.Count; i < n; i++)
                {
                    var tab = (Tabs)i;
                    screens.Add(AbstractTab.Create(
                        index: i,
                        claimableCount: claimableCount,
                        content: tab switch
                        {
                            Tabs.Buy => MarketplaceBuyTab.Create(
                                searchData: State.searchData,
                                tagFilter: State.tagFilter,
                                buildingEntityId: Props.buildingEntityId,
                                claimEntityId: State.claimEntityId,
                                onSearch: SetSearchData,
                                onTagFilter: SetTagFilter,
                                onInspection: SetInspection),
                            Tabs.Sell => MarketplaceSellTab.Create(
                                searchData: State.searchData,
                                buildingEntityId: Props.buildingEntityId,
                                claimEntityId: State.claimEntityId,
                                onSearch: SetSearchData,
                                onInspection: SetInspection),
                            Tabs.Orders => MarketplaceOrdersTab.Create(
                                buildingEntityId: Props.buildingEntityId,
                                claimEntityId: State.claimEntityId,
                                closedOrders: State.closedOrders,
                                onInspection: SetInspection)
                        }));
                }

                return TabNavigator.Create(index: State.tabIndex, screens: screens, onNavigation: SetTabIndex);
            }

            private void OnBuildingUpdate(EventContext ctx, BuildingState oldValue, BuildingState newValue)
            {
                if (newValue.EntityId != Props.buildingEntityId) return;

                Setup(newValue);
            }

            private void OnClosedListingInsert(EventContext ctx, ClosedListingState newValue)
            {
                if (newValue.OwnerEntityId != Player.LocalEntityId) return;
                AddClosedOrder(newValue);
            }
            private void OnClosedListingDelete(EventContext ctx, ClosedListingState oldValue)
            {
                if (oldValue.OwnerEntityId != Player.LocalEntityId) return;
                RemoveClosedOrder(oldValue);
            }

            private void Setup(BuildingState state)
            {
                SetClaimEntityId(state.ClaimEntityId);

                SetClosedOrders(RishList<MarketplaceClosedOrder>.Null);
                var closedOrders = SpacetimeService.conn.Db.ClosedListingState.Iter();
                foreach (var order in closedOrders)
                {
                    if (order.OwnerEntityId != Player.LocalEntityId) continue;
                    AddClosedOrder(order);
                }
            }

            private void AddClosedOrder(ClosedListingState state)
            {
                var itemStack = state?.ItemStack;
                if (itemStack is not { Quantity: > 0 }) return;

                using (ManagedContext.New())
                {
                    var added = false;
                    var orders = new RishList<MarketplaceClosedOrder>();
                    foreach (var buyOrder in State.closedOrders)
                    {
                        if (!added && buyOrder.claimEntityId == state.ClaimEntityId && buyOrder.itemId == itemStack.ItemId && buyOrder.itemType == itemStack.ItemType)
                        {
                            orders.Add(new MarketplaceClosedOrder
                            {
                                claimEntityId = buyOrder.claimEntityId,
                                itemId = buyOrder.itemId,
                                itemType = buyOrder.itemType,
                                quantity = buyOrder.quantity + itemStack.Quantity,
                                orders = new RishList<ulong> { buyOrder.orders, state.EntityId }
                            });
                            added = true;
                        }
                        else
                        {
                            //TODO: Investigate and fix this inside Rish so this workaround below is no longer needed
                            //orders.Add(buyOrder);
                            orders.Add(new MarketplaceClosedOrder
                            {
                                claimEntityId = buyOrder.claimEntityId,
                                itemId = buyOrder.itemId,
                                itemType = buyOrder.itemType,
                                quantity = buyOrder.quantity,
                                orders = new RishList<ulong> { buyOrder.orders }
                            });
                        }
                    }

                    if (!added)
                    {
                        orders.Add(new MarketplaceClosedOrder
                        {
                            claimEntityId = state.ClaimEntityId,
                            itemId = itemStack.ItemId,
                            itemType = itemStack.ItemType,
                            quantity = itemStack.Quantity,
                            orders = state.EntityId
                        });
                    }

                    SetClosedOrders(orders);
                }
            }
            private void RemoveClosedOrder(ClosedListingState state)
            {
                var itemStack = state?.ItemStack;
                if (itemStack is not { Quantity: > 0 }) return;

                using (ManagedContext.New())
                {
                    var closedOrders = new RishList<MarketplaceClosedOrder>();
                    foreach (var buyOrder in State.closedOrders)
                    {
                        var found = false;
                        var orders = new RishList<ulong>();
                        foreach (var order in buyOrder.orders)
                        {
                            if (order == state.EntityId)
                            {
                                found = true;
                                continue;
                            }

                            orders.Add(order);
                        }

                        if (found)
                        {
                            var quantity = Mathf.Max(buyOrder.quantity - itemStack.Quantity, 0);
                            if (orders.Count > 0 && quantity > 0)
                            {
                                closedOrders.Add(new MarketplaceClosedOrder
                                {
                                    claimEntityId = buyOrder.claimEntityId,
                                    itemId = buyOrder.itemId,
                                    itemType = buyOrder.itemType,
                                    quantity = quantity,
                                    orders = orders
                                });
                            }
                        }
                        else
                        {
                            //TODO: Investigate and fix this inside Rish so this workaround below is no longer needed
                            // closedOrders.Add(buyOrder);
                            closedOrders.Add(new MarketplaceClosedOrder
                            {
                                claimEntityId = buyOrder.claimEntityId,
                                itemId = buyOrder.itemId,
                                itemType = buyOrder.itemType,
                                quantity = buyOrder.quantity,
                                orders = new RishList<ulong> { buyOrder.orders }
                            });
                        }
                    }

                    SetClosedOrders(closedOrders);
                }
            }

            private void SetTagFilter(string v) => SetTagFilter((RishString)v);
        }

        [RishValueType]
        public struct ContentProps
        {
            public ulong buildingEntityId;
        }

        [RishValueType]
        public struct ContentState
        {
            public ulong claimEntityId;
            public int tabIndex;
            public Element inspection;

            public RishList<MarketplaceClosedOrder> closedOrders;

            public SearchData searchData;
            public RishString tagFilter;

        }
    }
}
