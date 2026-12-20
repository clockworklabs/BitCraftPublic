using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using Unity.Properties;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceOrdersTab
    {
        public partial class ClosedListing : RishElement<ClosedListingProps, ClosedListingState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.ClosedListingState.OnUpdate += OnClosedListingUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.ClosedListingState.OnUpdate -= OnClosedListingUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => MarketplaceModal.Listing.Create(
                itemId: Props.itemId,
                itemType: Props.itemType,
                amount: State.quantity,
                interaction: MarketplaceModal.Listing.InteractionType.Claim,
                disabled: Props.originClaimEntityId != Props.claimEntityId,
                disabledTooltipText: $"Visit a marketplace in '{{0}}' to collect this order|~{OriginName}",
                rarity: Props.itemType switch
                {
                    ItemType.Item => ItemDesc.Get(Props.itemId)?.Rarity,
                    ItemType.Cargo => CargoDesc.Get(Props.itemId)?.Rarity
                },
                action: Sappy.OnAction);

            private string OriginName => ClaimState.Get(Props.originClaimEntityId)?.CensoredName ?? $"Claim {{0}}|~{Props.originClaimEntityId}";

            [SapTarget]
            private void OnAction()
            {
                if (Props.originClaimEntityId != Props.claimEntityId) return;

                foreach (var entityId in Props.entityId)
                {
                    SpacetimeService.conn.Reducers.OrderCollect(
                        new PlayerOrderCollectRequest
                        {
                            BuildingEntityId = Props.buildingEntityId, // Why do we need this?
                            ClosedListingEntityId = entityId
                        });
                }
            }

            private void OnClosedListingUpdate(EventContext ctx, BitCraft.Spacetime.ClosedListingState oldValue, BitCraft.Spacetime.ClosedListingState newValue)
            {
                if (!Props.entityId.Contains(newValue.EntityId)) return;

                Remove(oldValue);
                Add(newValue);
            }

            private void Add(BitCraft.Spacetime.ClosedListingState state)
            {
                var quantity = state?.ItemStack?.Quantity ?? 0;
                SetQuantity(State.quantity + quantity);
            }
            private void Remove(BitCraft.Spacetime.ClosedListingState state)
            {
                var quantity = state?.ItemStack.Quantity ?? 0;
                SetQuantity(State.quantity - quantity);
            }

            private void Setup()
            {
                SetQuantity(0);
                foreach (var entityId in Props.entityId)
                {
                    Add(SpacetimeService.conn.Db.ClosedListingState.EntityId.Find(entityId));
                }
            }
        }

        [RishValueType]
        public struct ClosedListingProps
        {
            public int itemId;
            public ItemType itemType;
            public RishList<ulong> entityId;
            public ulong buildingEntityId;
            public ulong claimEntityId;
            public ulong originClaimEntityId;

            [IgnoreComparison]
            public Action<ulong> action;
        }

        [RishValueType]
        public struct ClosedListingState
        {
            public int quantity;
        }
    }
}
