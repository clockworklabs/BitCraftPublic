using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public static class ShopModalCommon
    {
        /// <summary>
        /// Looks for any item or cargo in a trade order and returns the stack.
        /// </summary>
        /// <param name="tradeOrderState"></param>
        /// <param name="itemStack"></param>
        /// <returns></returns>
        public static bool GetOffer(this TradeOrderState tradeOrderState, out List<ItemStack> itemStacks)
        {
            if (tradeOrderState != null)
            {
                //check items
                if (tradeOrderState.OfferItems != null &&
                    tradeOrderState.OfferedItemStacks.Any())
                {
                    itemStacks = tradeOrderState.OfferedItemStacks;
                    return true;
                }
            }

            itemStacks = null;
            return false;
        }

        /// <summary>
        /// Get required items and cargo for trade.
        /// </summary>
        /// <param name="tradeOrderState"></param>
        /// <param name="required"></param>
        /// <returns></returns>
        public static bool GetRequired(this TradeOrderState tradeOrderState, out List<ItemStack> required)
        {
            required = new List<ItemStack>();
            if (tradeOrderState == null) return false;

            //add items
            if (tradeOrderState.RequiredItemStacks != null)
            {
                for (var i = 0; i < tradeOrderState.RequiredItemStacks.Count; i++)
                {
                    required.Add(tradeOrderState.RequiredItemStacks[i]);
                }
            }

            return required.Count > 0;
        }

        /// <summary>
        /// Sum of offer items and cargo id.
        /// </summary>
        /// <param name="tradeOrderState"></param>
        /// <returns></returns>
        public static int GetOfferCount(TradeOrderState tradeOrderState)
        {
            if (tradeOrderState == null) return 0;
            var count = 0;

            if (tradeOrderState.OfferItems != null)
            {
                count += tradeOrderState.OfferedItemStacks.Count;
            }

            return count;
        }

        /// <summary>
        /// Sum of required items and cargo id.
        /// </summary>
        /// <param name="tradeOrderState"></param>
        /// <returns></returns>
        public static int GetRequiredCount(this TradeOrderState tradeOrderState)
        {
            if (tradeOrderState == null) return 0;
            var count = 0;

            if (tradeOrderState.RequiredItems != null)
            {
                count += tradeOrderState.RequiredItemStacks.Count;
            }

            return count;
        }

        /// <summary>
        /// Name of either the cargo or item name.
        /// </summary>
        /// <param name="itemStack"></param>
        /// <returns></returns>
        public static string GetName(this ItemStack itemStack)
        {
            return itemStack != null ? itemStack.ItemType == ItemType.Cargo ? itemStack.Cargo.Name : itemStack.Item.Name : null;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="itemStack"></param>
        /// <param name="selectable"></param>
        /// <param name="action"></param>
        /// <returns></returns>
        // TODO: We should remove this and instead create a wrapper element
        [RequiresManagedContext]
        public static Element CreateItemElement(UIItemStack itemStack, bool disabled = false, bool error = false, bool selectable = false, bool selected = false, Action action = null)
        {
            var itemId = itemStack.id;
            var quantity = itemStack.quantity;
            if (itemId <= 0 || quantity <= 0)
            {
                return Element.Null;
            }

            var isCargo = itemStack.isCargo;

            //item instance or cargo
            return StopPointerDownPropagation.Create(
                content: isCargo
                    ? CargoInstance.Create(
                        id: itemId,
                        quantity: quantity,
                        disabled: disabled,
                        error: error,
                        selectable: selectable,
                        selected: selected,
                        action: action
                        /*isNew: State.isNew,*/)
                    : ItemInstance.Create(
                        id: itemId,
                        quantity: quantity,
                        disabled: disabled,
                        error: error,
                        selected: selected,
                        selectable: selectable,
                        action: action));
        }


        /// <summary>
        /// Get the max listings of a building entity.
        /// </summary>
        /// <param name="buildingEntityId"></param>
        /// <returns></returns>
        public static int GetMaxListings(ulong buildingEntityId)
        {
            var maxListings = 0;
            if (BuildingState.TryGet(buildingEntityId, out var buildingState) &&
                BuildingDesc.TryGet(buildingState.BuildingDescriptionId, out var buildingDesc))
            {
                //note: trading post does not have this function.
                var function = buildingDesc.Functions.FirstOrDefault(a => a.TradeOrders > 0);
                if (function != null)
                {
                    maxListings = function.TradeOrders;
                }
            }
            if (DeployableStateV2.TryGet(buildingEntityId, out var deployable) &&
                DeployableDesc.TryGet(deployable.DeployableDescriptionId, out var deployableDesc))
            {
                maxListings = deployableDesc.Barter;
            }

            return maxListings;
        }

        /// <summary>
        /// Determine how many orders the local player can trade for.
        /// </summary>
        /// <param name="order"></param>
        /// <returns></returns>
        public static int GetNumOrdersPlayerCanAfford(TradeOrderState order, uint treasury) => GetNumOrdersPlayerCanAfford(order, order.AvailableStock(treasury));
        public static int GetNumOrdersPlayerCanAfford(TradeOrderState order, int shopStock)
        {
            var affordableOrderCount = -1;
            var inventories = BuildingState.TryGet(order.ShopEntityId, out var buildingState) ? InventoryState.GetNearbyPlayerInventories(Player.Local, buildingState).ToArray() : InventoryState.GetNearbyPlayerInventories(Player.Local, DeployableStateV2.Get(order.ShopEntityId)).ToArray();

            //get max number of each item
            foreach (var requiredItem in order.RequiredItemStacks)
            {
                var playerQuantity = inventories.Sum(x => x.QuantityOf(requiredItem.ItemType, requiredItem.ItemId));

                //if player cannot afford one of the items, they cannot afford the trade
                if (playerQuantity < requiredItem.Quantity) return 0;

                var maxAffordable = requiredItem.Quantity == 0 ? shopStock : playerQuantity / requiredItem.Quantity;

                //take min to consider limiting item
                if (affordableOrderCount < 0 ||
                    maxAffordable < affordableOrderCount)
                {
                    affordableOrderCount = maxAffordable;
                }
            }

            return Math.Min(affordableOrderCount, shopStock);
        }

        // TODO: Sort results by in stock and requirements met
        public static IEnumerable<TradeOrderState> GetDisplayedTradeOrders(ulong shopEntityId, bool isTravelerShop)
        {
            return isTravelerShop
                ? SpacetimeService.conn.Db.TradeOrderState.ShopEntityId.Filter(shopEntityId).Where(a =>
                    TravelerTradeOrderDesc.TryGet(a.TravelerTradeOrderId, out var travelerTradeOrderDesc) &&
                    (!travelerTradeOrderDesc.HideIfRequirementsAreNotMet || LocalPlayerMeetsTravelerTradeOrderRequirements(travelerTradeOrderDesc)) &&
                    (!travelerTradeOrderDesc.HideWithoutRequiredKnowledge || LocalPlayerMeetsRequiredKnowledges(travelerTradeOrderDesc)) &&
                    (!travelerTradeOrderDesc.HideWithBlockingKnowledges || LocalPlayerMeetsBlockingKnowledges(travelerTradeOrderDesc)))
                : SpacetimeService.conn.Db.TradeOrderState.ShopEntityId.Filter(shopEntityId).Where(to => TradeOrderState.Get(to.EntityId) != null); // LIKELY A SPACETIMEDB SDK BUG, the WHERE shouldn't be needed
        }

        public static bool LocalPlayerMeetsTravelerTradeOrderRequirements(TravelerTradeOrderDesc travelerTradeOrderDesc)
        {
            //validate achievements
            foreach (var achievementId in travelerTradeOrderDesc.AchievementRequirements)
            {
                if (!AchievementDesc.TryGet(achievementId, out var achievement)) return false;

                if (achievement.GetCompletion() < 1) return false;
            }

            //validate level requirement
            foreach (var levelRequirement in travelerTradeOrderDesc.LevelRequirements)
            {
                if (Player.Local.State.LevelInSkill(levelRequirement.SkillId) < levelRequirement.Level) return false;
            }

            return true;
        }

        public static bool LocalPlayerMeetsRequiredKnowledges(TravelerTradeOrderDesc travelerTradeOrderDesc)
        {
            if (travelerTradeOrderDesc.RequiredKnowledges.Count > 0)
            {
                // Need one of the required knowledges to enable
                if (travelerTradeOrderDesc.RequiredKnowledges.FirstOrDefault(knowledgeId => Discovery.AcquiredSecondaryKnowledge(knowledgeId)) == 0)
                {
                    return false;
                }
            }
            return true;
        }

        public static bool LocalPlayerMeetsBlockingKnowledges(TravelerTradeOrderDesc travelerTradeOrderDesc)
        {
            if (travelerTradeOrderDesc.BlockingKnowledges.Count > 0)
            {
                // Need all of the required knowledges to disable
                if (travelerTradeOrderDesc.BlockingKnowledges.All(knowledgeId => Discovery.AcquiredSecondaryKnowledge(knowledgeId)))
                {
                    return false;
                }
            }
            return true;
        }
    }
}