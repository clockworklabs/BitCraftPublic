using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceSellTab
    {
        public partial class Listing : RishElement<ListingProps, ListingState>, IMountingListener, IPropsListener
        {
            private Dictionary<ulong, int> Orders { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert += OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.BuyOrderState.OnInsert -= OnBuyOrderInsert;
                SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
                SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderUpdate;

                Orders.Clear();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(SpacetimeService.conn.Db.BuyOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => MarketplaceModal.Listing.Create(
                itemId: Props.itemId,
                itemType: Props.itemType,
                unitPrice: State.unitPrice,
                amount: Props.stock,
                rarity: Props.itemType switch
                {
                    ItemType.Item => ItemDesc.Get(Props.itemId)?.Rarity,
                    ItemType.Cargo => CargoDesc.Get(Props.itemId)?.Rarity
                },
                action: Sappy.OnAction);

            [SapTarget]
            private void OnAction() => Props.action?.Invoke(Props.itemType, Props.itemId);

            private void OnBuyOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemId != Props.itemId || newValue.ItemType != (int)Props.itemType) return;

                AddOrder(newValue);
            }
            private void OnBuyOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.ItemId != Props.itemId || oldValue.ItemType != (int)Props.itemType) return;

                RemoveOrder(oldValue);
            }
            private void OnBuyOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
            {
                if (newValue.ItemType == oldValue.ItemType && newValue.ItemId == oldValue.ItemId)
                {
                    if (newValue.ItemId == Props.itemId && newValue.ItemType == (int)Props.itemType)
                    {
                        UpdateOrder(newValue);
                    }
                }
                else
                {
                    if (oldValue.ItemId == Props.itemId && oldValue.ItemType == (int)Props.itemType)
                    {
                        RemoveOrder(oldValue);
                    }
                    else if (newValue.ItemId == Props.itemId && newValue.ItemType == (int)Props.itemType)
                    {
                        AddOrder(newValue);
                    }
                }
            }

            private void Setup(IEnumerable<AuctionListingState> orders)
            {
                Orders.Clear();
                ResetState();
                foreach (var order in orders)
                {
                    AddOrder(order, true);
                }

                UpdateState();
            }

            private void AddOrder(AuctionListingState state, bool initialSetup = false)
            {
                Orders.Add(state.EntityId, state.PriceThreshold);

                if (!initialSetup)
                {
                    UpdateState();
                }
            }
            private void RemoveOrder(AuctionListingState state)
            {
                Orders.Remove(state.EntityId);

                UpdateState();
            }
            private void UpdateOrder(AuctionListingState state)
            {
                Orders[state.EntityId] = state.PriceThreshold;

                UpdateState();
            }

            private void UpdateState()
            {
                var maxPrice = int.MinValue;
                foreach (var (_, price) in Orders)
                {
                    maxPrice = Mathf.Max(price, maxPrice);
                }

                SetUnitPrice(maxPrice);
            }
        }

        [RishValueType]
        public struct ListingProps
        {
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;
            public int stock;

            [IgnoreComparison]
            public Action<ItemType, int> action;
        }

        [RishValueType]
        public struct ListingState
        {
            public int unitPrice;
        }
    }
}