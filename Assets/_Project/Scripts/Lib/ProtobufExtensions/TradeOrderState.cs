using System.Linq;
using System;
using System.Collections.Generic;

namespace BitCraft.Spacetime
{
    public partial class TradeOrderState
    {
        public static TradeOrderState Get(ulong entityId) => SpacetimeService.conn.Db.TradeOrderState.EntityId.Find(entityId);
        public static bool TryGet(ulong entityId, out TradeOrderState result)
        {
            result = Get(entityId);
            return result != null;
        }

        public TradeOrderState Clone() => new TradeOrderState
        {
            EntityId = EntityId,
            ShopEntityId = ShopEntityId,
            RemainingStock = RemainingStock,
            OfferItems = OfferItems.Select(i => i.Clone()).ToList(),
            RequiredItems = RequiredItems.Select(i => i.Clone()).ToList(),
        };

        public int AvailableStock(uint treasury)
        {
            var isBarter = false;
            if (BuildingState.TryGet(ShopEntityId, out var building))
            {
                isBarter = building.Description.HasCategory(BuildingCategory.Barter);
            }
            else if (DeployableStateV2.TryGet(ShopEntityId, out var deployable))
            {
                var desc = DeployableDesc.Get(deployable.DeployableDescriptionId);
                isBarter = desc.Barter > 0;
            }

            if (!isBarter)
            {
                return RemainingStock;
            }

            return GetBarterAvailableStock(this, InventoryState.GetAllByOwner(ShopEntityId), treasury);
        }

        public static int GetBarterAvailableStock(TradeOrderState state, List<InventoryState> inventories, uint treasury)
        {
            var available = int.MaxValue;
            foreach (var item in state.OfferedItemStacks)
            {
                var count = 0;
                foreach (var inventory in inventories)
                {
                    if (item.ItemType == ItemType.Item)
                    {
                        if (!inventory.HoldsItems)
                        {
                            continue;
                        }

                        count += item.Quantity > 0
                            ? inventory.QuantityOfItem(item.ItemId) / item.Quantity
                            : 0;

                        if (item.IsHexCoin) // HexCoin
                        {
                            count += (int)treasury;
                        }
                    }
                    else
                    {
                        if (!inventory.HoldsCargo)
                        {
                            continue;
                        }
                        count += inventory.QuantityOfCargo(item.ItemId);
                    }
                }

                if (count == 0)
                {
                    return 0;
                }
                else
                {
                    available = Math.Min(available, count);
                }
            }

            return Math.Min(state.RemainingStock, available);
        }


        public List<ItemStack> OfferedItemStacks
        {
            get
            {
                if (TravelerTradeOrderDesc.TryGet(TravelerTradeOrderId, out var tradeOrderDesc))
                {
                    return tradeOrderDesc.OfferItems;
                }
                return OfferItems;
            }
        }

        public List<ItemStack> RequiredItemStacks
        {
            get
            {
                if (TravelerTradeOrderDesc.TryGet(TravelerTradeOrderId, out var tradeOrderDesc))
                {
                    return tradeOrderDesc.RequiredItems;
                }
                return RequiredItems;
            }
        }

        public IEnumerable<ItemStack> GetOfferedItemStacks()
        {
            foreach (var offeredItemStack in OfferedItemStacks)
            {
                yield return offeredItemStack;
            }
        }

        public IEnumerable<ItemStack> GetRequiredItemStacks()
        {
            foreach (var requiredItemStack in RequiredItemStacks)
            {
                yield return requiredItemStack;
            }
        }

        public const int MarketModeCurrencyId = 1; // HexCoins

        public bool IsMarketBuy()
        {
            var firstOffer = OfferedItemStacks.FirstOrDefault();
            if (firstOffer == null)
            {
                return false;
            }

            return firstOffer.ItemType == ItemType.Item && firstOffer.ItemId == MarketModeCurrencyId;
        }

        public bool IsMarketSell()
        {
            var firstRequired = RequiredItemStacks.FirstOrDefault();
            if (firstRequired == null)
            {
                return false;
            }

            return firstRequired.ItemType == ItemType.Item && firstRequired.ItemId == MarketModeCurrencyId;
        }

        public bool TryFindMarketPairEntityId(out ulong entityId) => TryFindMarketPairEntityId(SpacetimeService.conn.Db.TradeOrderState.ShopEntityId.Filter(ShopEntityId), out entityId);
        public bool TryFindMarketPairEntityId(IEnumerable<ulong> allOrders, out ulong entityId) => TryFindMarketPairEntityId(allOrders.Select(Get), out entityId);
        public bool TryFindMarketPairEntityId(IEnumerable<TradeOrderState> allOrders, out ulong entityId)
        {
            if (IsMarketBuy())
            {
                var requiredItemStack = RequiredItemStacks.FirstOrDefault();
                var sellTradeOrder = allOrders.FirstOrDefault(x => x.GetOfferedItemStacks().Any(y => y.ItemType == requiredItemStack.ItemType && y.ItemId == requiredItemStack.ItemId));

                entityId = sellTradeOrder?.EntityId ?? 0;
                return entityId > 0;
            }

            if (IsMarketSell())
            {
                var offeredItemStack = OfferedItemStacks.FirstOrDefault();
                var buyTradeOrder = allOrders.FirstOrDefault(x => x.GetRequiredItemStacks().Any(y => y.ItemType == offeredItemStack.ItemType && y.ItemId == offeredItemStack.ItemId));

                entityId = buyTradeOrder?.EntityId ?? 0;
                return entityId > 0;
            }

            entityId = 0;
            return false;
        }
    }
}