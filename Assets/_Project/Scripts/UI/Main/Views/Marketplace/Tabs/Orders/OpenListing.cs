using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class OpenListing : RishElement<OpenListingProps, OpenListingState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderStateUpdate;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderStateUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderStateUpdate;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderStateUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(SpacetimeService.conn.Db.BuyOrderState.EntityId.Find(Props.entityId));
                Setup(SpacetimeService.conn.Db.SellOrderState.EntityId.Find(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => State.itemId > 0
                ? MarketplaceModal.Listing.Create(
                    itemId: State.itemId,
                    itemType: State.itemType,
                    amount: State.quantity,
                    unitPrice: State.unitPrice,
                    interaction: MarketplaceModal.Listing.InteractionType.Edit,
                    disabled: State.claimEntityId != Props.claimEntityId,
                    disabledTooltipText: $"Visit a marketplace in '{{0}}' to edit or cancel this order|~{OriginName}",
                    rarity: State.itemType switch
                    {
                        ItemType.Item => ItemDesc.Get(State.itemId)?.Rarity,
                        ItemType.Cargo => CargoDesc.Get(State.itemId)?.Rarity
                    },
                    action: Sappy.OnAction)
                : Element.Null;

            private string OriginName => ClaimState.Get(State.claimEntityId)?.CensoredName ?? $"Claim {{0}}|~{State.claimEntityId}";

            [SapTarget]
            private void OnAction()
            {
                if (State.claimEntityId == Props.claimEntityId) Props.action?.Invoke(Props.entityId);
            }

            private void OnBuyOrderStateUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }
            private void OnSellOrderStateUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(AuctionListingState state)
            {
                if (state == null) return;
                SetClaimEntityId(state.ClaimEntityId);
                SetItemId(state.ItemId);
                SetItemType((ItemType)state.ItemType);
                SetQuantity(state.Quantity);
                SetUnitPrice(state.PriceThreshold);
            }
        }

        [RishValueType]
        public struct OpenListingProps
        {
            public ulong entityId;
            public ulong claimEntityId;

            [IgnoreComparison]
            public Action<ulong> action;
        }

        [RishValueType]
        public struct OpenListingState
        {
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;
            public int quantity;
            public int unitPrice;
        }
    }
}