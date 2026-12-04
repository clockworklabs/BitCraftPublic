using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class MarketplaceBuyTab
    {
        public partial class Listing : RishElement<ListingProps, ListingState>, IMountingListener, IPropsListener
        {
            private Dictionary<ulong, OrderDetails> Orders { get; } = new();

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert += OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.SellOrderState.OnInsert -= OnSellOrderInsert;
                SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
                SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderUpdate;

                Orders.Clear();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(SpacetimeService.conn.Db.SellOrderState.Item.Filter((Props.itemId, (int)Props.itemType)));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => MarketplaceModal.Listing.Create(
                itemId: Props.itemId,
                itemType: Props.itemType,
                unitPrice: State.unitPrice,
                amount: State.availability,
                rarity: Props.itemType switch
                {
                    ItemType.Item => ItemDesc.Get(Props.itemId)?.Rarity,
                    ItemType.Cargo => CargoDesc.Get(Props.itemId)?.Rarity
                },
                action: Sappy.OnAction);

            [SapTarget]
            private void OnAction() => Props.action?.Invoke(Props.itemType, Props.itemId);

            private void OnSellOrderInsert(EventContext ctx, AuctionListingState newValue)
            {
                if (newValue.ItemId != Props.itemId || newValue.ItemType != (int)Props.itemType) return;

                AddOrder(newValue);
            }
            private void OnSellOrderDelete(EventContext ctx, AuctionListingState oldValue)
            {
                if (oldValue.ItemId != Props.itemId || oldValue.ItemType != (int)Props.itemType) return;

                RemoveOrder(oldValue);
            }
            private void OnSellOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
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
                Orders.Add(state.EntityId, new OrderDetails
                {
                    unitPrice = state.PriceThreshold,
                    availability = state.Quantity
                });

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
                Orders[state.EntityId] = new OrderDetails
                {
                    unitPrice = state.PriceThreshold,
                    availability = state.Quantity
                };

                UpdateState();
            }

            private void UpdateState()
            {
                int minPrice;
                var availability = 0;
                if (Orders.Count > 0)
                {
                    minPrice = int.MaxValue;
                    foreach (var (_, order) in Orders)
                    {
                        minPrice = Mathf.Min(order.unitPrice, minPrice);
                        availability += order.availability;
                    }
                }
                else
                {
                    minPrice = 0;
                }

                SetUnitPrice(minPrice);
                SetAvailability(availability);
            }

            private struct OrderDetails
            {
                public int unitPrice;
                public int availability;
            }
        }

        [RishValueType]
        public struct ListingProps
        {
            public ulong claimEntityId;
            public int itemId;
            public ItemType itemType;

            [IgnoreComparison]
            public Action<ItemType, int> action;
        }

        [RishValueType]
        public struct ListingState
        {
            public int unitPrice;
            public int availability;
        }
    }
}