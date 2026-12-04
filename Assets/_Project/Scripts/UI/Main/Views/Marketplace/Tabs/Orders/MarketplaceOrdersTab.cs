using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab : RishElement<MarketplaceOrdersTabProps, MarketplaceOrdersTabState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.SellOrderState.OnInsert += OnSellOrderInsert;
            SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
            SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnBuyOrderInsert;
            SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnSellOrderInsert;
            SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
            SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnBuyOrderInsert;
            SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
        }

        void IPropsListener.PropsDidChange()
        {
            Setup();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => VScrollView.Create(
            className: "flex-grow-1",
            gap: 3,
            children: new Children
            {
                ClosedOrders.Create(claimEntityId: Props.claimEntityId, buildingEntityId: Props.buildingEntityId, orders: Props.closedOrders),
                OpenOrders.Create(
                    key: 1,
                    title: "Buy Orders",
                    emptyText: "No buy orders",
                    claimEntityId: Props.claimEntityId,
                    buildingEntityId: Props.buildingEntityId,
                    orders: State.buyOrders,
                    onInspection: InspectBuyOrder),
                OpenOrders.Create(
                    key: 2,
                    title: "Sell Orders",
                    emptyText: "No sell orders",
                    orders: State.sellOrders,
                    claimEntityId: Props.claimEntityId,
                    buildingEntityId: Props.buildingEntityId,
                    onInspection: InspectSellOrder)
            });

        private void InspectBuyOrder(ulong entityId) => Inspect(entityId, MarketplaceModal.OrderType.Buy);
        private void InspectSellOrder(ulong entityId) => Inspect(entityId, MarketplaceModal.OrderType.Sell);

        private void Inspect(ulong entityId, MarketplaceModal.OrderType orderType)
        {
            var order = orderType == MarketplaceModal.OrderType.Buy
                ? SpacetimeService.conn.Db.BuyOrderState.EntityId.Find(entityId)
                : SpacetimeService.conn.Db.SellOrderState.EntityId.Find(entityId);
            if (order == null || order.ClaimEntityId != Props.claimEntityId) return;

            using (ManagedContext.New())
            {
                Inspect(Inspection.Create(
                    entityId: entityId,
                    orderType: orderType,
                    claimEntityId: Props.claimEntityId,
                    buildingEntityId: Props.buildingEntityId,
                    goBackAction: ClearInspection));
            }
        }
        private void ClearInspection() => Inspect(Element.Null);
        private void Inspect(Element element) => Props.onInspection?.Invoke(element);

        private void OnSellOrderInsert(EventContext ctx, AuctionListingState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId) return;
            AddSellOrder(newValue);
        }
        private void OnSellOrderDelete(EventContext ctx, AuctionListingState oldValue)
        {
            if (oldValue.OwnerEntityId != Player.LocalEntityId) return;
            RemoveSellOrder(oldValue);
        }
        private void OnBuyOrderInsert(EventContext ctx, AuctionListingState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId) return;
            AddBuyOrder(newValue);
        }
        private void OnBuyOrderDelete(EventContext ctx, AuctionListingState oldValue)
        {
            if (oldValue.OwnerEntityId != Player.LocalEntityId) return;
            RemoveBuyOrder(oldValue);
        }

        private void Setup()
        {
            SetBuyOrders(RishList<ulong>.Null);
            var buyOrders = SpacetimeService.conn.Db.BuyOrderState.OwnerEntityId.Filter(Player.LocalEntityId);
            foreach (var order in buyOrders)
            {
                AddBuyOrder(order);
            }
            SetSellOrders(RishList<ulong>.Null);
            var sellOrders = SpacetimeService.conn.Db.SellOrderState.OwnerEntityId.Filter(Player.LocalEntityId);
            foreach (var order in sellOrders)
            {
                AddSellOrder(order);
            }
        }

        private void AddBuyOrder(AuctionListingState state)
        {
            using (ManagedContext.New())
            {
                SetBuyOrders(new RishList<ulong> { State.buyOrders, state.EntityId });
            }
        }
        private void RemoveBuyOrder(AuctionListingState state)
        {
            using (ManagedContext.New())
            {
                var entityId = state.EntityId;
                var orders = new RishList<ulong>();
                foreach (var otherEntityId in State.buyOrders)
                {
                    if (otherEntityId == entityId) continue;
                    orders.Add(otherEntityId);
                }

                SetBuyOrders(orders);
            }
        }
        private void AddSellOrder(AuctionListingState state)
        {
            using (ManagedContext.New())
            {
                SetSellOrders(new RishList<ulong> { State.sellOrders, state.EntityId });
            }
        }
        private void RemoveSellOrder(AuctionListingState state)
        {
            using (ManagedContext.New())
            {
                var entityId = state.EntityId;
                var orders = new RishList<ulong>();
                foreach (var otherEntityId in State.sellOrders)
                {
                    if (otherEntityId == entityId) continue;
                    orders.Add(otherEntityId);
                }

                SetSellOrders(orders);
            }
        }
    }

    [RishValueType]
    public struct MarketplaceClosedOrder
    {
        public ulong claimEntityId;
        public RishList<ulong> orders;
        public int itemId;
        public ItemType itemType;
        public int quantity;
    }

    [RishValueType]
    public struct MarketplaceOrdersTabProps
    {
        public ulong buildingEntityId;
        public ulong claimEntityId;
        public RishList<MarketplaceClosedOrder> closedOrders;

        [IgnoreComparison]
        public Action<Element> onInspection;
    }

    [RishValueType]
    public struct MarketplaceOrdersTabState
    {
        public RishList<ulong> buyOrders;
        public RishList<ulong> sellOrders;
    }
}
