using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications : RishElement<RecipeNotificationsProps>, IMountingListener
    {
        private static ulong Key { get; set; }

        private List<int> _discoveredRecipes = new();

        private Queue<RecipeNotification> RecipesQueue { get; } = new();
        private Queue<EmpireNotification> EmpireQueue { get; } = new();
        private Queue<MarketplaceNotification> MarketplaceQueue { get; } = new();

        private int TotalCount => RecipesQueue.Count + EmpireQueue.Count + MarketplaceQueue.Count;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.KnowledgeConstructionState.OnUpdate += OnConstructionDiscovery;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate += OnCraftingDiscovery;
            SpacetimeService.conn.Db.KnowledgePavingState.OnUpdate += OnPavingDiscovery;
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert += OnEmpireNotificationInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate += OnEmpirePlayerLogUpdate;
            SpacetimeService.conn.Db.BuyOrderState.OnUpdate += OnBuyOrderUpdate;
            SpacetimeService.conn.Db.BuyOrderState.OnDelete += OnBuyOrderDelete;
            SpacetimeService.conn.Db.SellOrderState.OnUpdate += OnSellOrderUpdate;
            SpacetimeService.conn.Db.SellOrderState.OnDelete += OnSellOrderDelete;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.KnowledgeConstructionState.OnUpdate -= OnConstructionDiscovery;
            SpacetimeService.conn.Db.KnowledgeCraftState.OnUpdate -= OnCraftingDiscovery;
            SpacetimeService.conn.Db.KnowledgePavingState.OnUpdate -= OnPavingDiscovery;
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert -= OnEmpireNotificationInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate -= OnEmpirePlayerLogUpdate;
            SpacetimeService.conn.Db.BuyOrderState.OnUpdate -= OnBuyOrderUpdate;
            SpacetimeService.conn.Db.BuyOrderState.OnDelete -= OnBuyOrderDelete;
            SpacetimeService.conn.Db.SellOrderState.OnUpdate -= OnSellOrderUpdate;
            SpacetimeService.conn.Db.SellOrderState.OnDelete -= OnSellOrderDelete;
        }

        protected override Element Render()
        {
            if (!Props.visible) return Element.Null;

            ulong key;
            Element element;
            if (EmpireQueue.TryPeek(out var empireNotification))
            {
                var total = empireNotification.index + (EmpireQueue.Count - 1);

                key = empireNotification.key;
                element = EmpireHighlight.Create(
                    index: empireNotification.index,
                    total: total,
                    entityId: empireNotification.entityId);
            }
            else if (MarketplaceQueue.TryPeek(out var marketplaceNotification))
            {
                var total = marketplaceNotification.index + (MarketplaceQueue.Count - 1);

                key = marketplaceNotification.key;
                element = marketplaceNotification.type switch
                {
                    MarketplaceOrderType.Buy => BuyOrderUpdate.Create(
                        index: marketplaceNotification.index,
                        total: total,
                        itemId: marketplaceNotification.itemId,
                        itemType: marketplaceNotification.itemType,
                        quantity: marketplaceNotification.quantity,
                        remaining: marketplaceNotification.remaining,
                        claimEntityId: marketplaceNotification.claimEntityId),
                    MarketplaceOrderType.Sell => SellOrderUpdate.Create(
                        index: marketplaceNotification.index,
                        total: total,
                        itemId: marketplaceNotification.itemId,
                        itemType: marketplaceNotification.itemType,
                        quantity: marketplaceNotification.quantity,
                        remaining: marketplaceNotification.remaining,
                        claimEntityId: marketplaceNotification.claimEntityId)
                };
            }
            else if (RecipesQueue.TryPeek(out var recipeNotification))
            {
                var total = recipeNotification.index + (RecipesQueue.Count - 1);

                key = recipeNotification.key;
                element = recipeNotification.type switch
                {
                    RecipeType.Crafting => NewCraftingRecipe.Create(
                        index: recipeNotification.index,
                        total: total,
                        recipeId: recipeNotification.id),
                    RecipeType.Construction => NewBuildingRecipe.Create(
                        index: recipeNotification.index,
                        total: total,
                        recipeId: recipeNotification.id),
                    RecipeType.Paving => NewPavingRecipe.Create(
                        index: recipeNotification.index,
                        total: total,
                        recipeId: recipeNotification.id),
                };
            }
            else
            {
                return Element.Null;
            }

            return Holder.Create(key: key, content: element, onExpiration: Sappy.Dequeue);
        }

        [SapTarget]
        private void Dequeue()
        {
            if (EmpireQueue.TryDequeue(out _) || MarketplaceQueue.TryDequeue(out _) || RecipesQueue.TryDequeue(out _))
            {
                Dirty();
            }
        }

        private void OnConstructionDiscovery(EventContext dbEvent, KnowledgeConstructionState oldValue, KnowledgeConstructionState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            Discovery.NewlyDiscovered(oldValue.Entries, newValue.Entries, ref _discoveredRecipes);
            foreach (var recipeId in _discoveredRecipes)
            {
                EnqueueRecipeNotification(RecipeType.Construction, recipeId);
            }
        }
        private void OnCraftingDiscovery(EventContext dbEvent, KnowledgeCraftState oldValue, KnowledgeCraftState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            Discovery.NewlyDiscovered(oldValue.Entries, newValue.Entries, ref _discoveredRecipes);
            foreach (var recipeId in _discoveredRecipes)
            {
                EnqueueRecipeNotification(RecipeType.Crafting, recipeId);
            }
        }
        private void OnPavingDiscovery(EventContext dbEvent, KnowledgePavingState oldValue, KnowledgePavingState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            Discovery.NewlyDiscovered(oldValue.Entries, newValue.Entries, ref _discoveredRecipes);
            foreach (var recipeId in _discoveredRecipes)
            {
                EnqueueRecipeNotification(RecipeType.Paving, recipeId);
            }
        }
        private void OnBuyOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId) return;

            EnqueueMarketplaceNotification(new MarketplaceNotificationData
            {
                type = MarketplaceOrderType.Buy,
                itemId = newValue.ItemId,
                itemType = newValue.ItemType,
                quantity = oldValue.Quantity - newValue.Quantity,
                remaining = newValue.Quantity,
                claimEntityId = newValue.ClaimEntityId
            });
        }
        private void OnBuyOrderDelete(EventContext ctx, AuctionListingState deletedValue)
        {
            if (deletedValue.OwnerEntityId != Player.LocalEntityId || ctx.Event is Event<Reducer>.Reducer { ReducerEvent: { Reducer: Reducer.OrderCancel } }) return;
            if (ctx.Event is Event<Reducer>.SubscribeApplied) { return; } //Transfering regions shouldn't show notifications

            EnqueueMarketplaceNotification(new MarketplaceNotificationData
            {
                type = MarketplaceOrderType.Buy,
                itemId = deletedValue.ItemId,
                itemType = deletedValue.ItemType,
                quantity = deletedValue.Quantity,
                remaining = 0,
                claimEntityId = deletedValue.ClaimEntityId
            });
        }
        private void OnSellOrderUpdate(EventContext ctx, AuctionListingState oldValue, AuctionListingState newValue)
        {
            if (newValue.OwnerEntityId != Player.LocalEntityId) return;

            EnqueueMarketplaceNotification(new MarketplaceNotificationData
            {
                type = MarketplaceOrderType.Sell,
                itemId = newValue.ItemId,
                itemType = newValue.ItemType,
                quantity = oldValue.Quantity - newValue.Quantity,
                remaining = newValue.Quantity,
                claimEntityId = newValue.ClaimEntityId
            });
        }
        private void OnSellOrderDelete(EventContext ctx, AuctionListingState deletedValue)
        {
            if (deletedValue.OwnerEntityId != Player.LocalEntityId || ctx.Event is Event<Reducer>.Reducer { ReducerEvent: { Reducer: Reducer.OrderCancel } }) return;
            if (ctx.Event is Event<Reducer>.SubscribeApplied) { return; } //Transfering regions shouldn't show notifications

            EnqueueMarketplaceNotification(new MarketplaceNotificationData
            {
                type = MarketplaceOrderType.Sell,
                itemId = deletedValue.ItemId,
                itemType = deletedValue.ItemType,
                quantity = deletedValue.Quantity,
                remaining = 0,
                claimEntityId = deletedValue.ClaimEntityId
            });
        }
        private void OnEmpirePlayerLogUpdate(Global.EventContext dbEvent, Global.EmpirePlayerLogState oldValue, Global.EmpirePlayerLogState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId || dbEvent.Event is Event<Global.Reducer>.Reducer { ReducerEvent: { Reducer: not Global.Reducer.SignIn } }) return;

            var notifications = SpacetimeService.global.Db.EmpireNotificationState.EmpireEntityId.Filter(newValue.EmpireEntityId)
                .Where(n => n.EntityId > oldValue.LastViewed &&
                            EmpireNotificationUtilities.DisplayEmpireEventSideNotification_Highlight(n) &&
                            SpacetimeService.conn.Db.EmpireNotificationDesc.Iter().FirstOrDefault(end => (int)end.NotificationType == (int)n.NotificationType) is { ShowOnLogin: true }).ToList();
            if (!notifications.Any()) return;
            notifications.Sort((n1, n2) => n1.EntityId.CompareTo(n2.EntityId));
            foreach (var notification in notifications)
            {
                EnqueueEmpireNotification(notification.EntityId);
            }
        }
        private void OnEmpireNotificationInsert(Global.EventContext dbEvent, Global.EmpireNotificationState insertedValue)
        {
            if (dbEvent == null ||
                dbEvent.Event is Event<Global.Reducer>.Reducer { ReducerEvent: { Reducer: Global.Reducer.SignIn } } ||
                !EmpireNotificationUtilities.DisplayEmpireEventSideNotification_Highlight(insertedValue)) return;

            EnqueueEmpireNotification(insertedValue.EntityId);
        }

        private void EnqueueRecipeNotification(RecipeType type, int id) =>
            EnqueueRecipeNotification(new RecipeNotificationData { id = id, type = type });
        private void EnqueueRecipeNotification(RecipeNotificationData data)
        {
            RecipesQueue.Enqueue(new RecipeNotification
            {
                key = Key++,
                index = RecipesQueue.Count > 0 ? RecipesQueue.Peek().index + RecipesQueue.Count : 1,
                data = data
            });

            if (TotalCount == 1)
            {
                Dirty();
            }
        }

        private void EnqueueEmpireNotification(ulong entityId) =>
            EnqueueEmpireNotification(new EmpireNotificationData { entityId = entityId });
        private void EnqueueEmpireNotification(EmpireNotificationData data)
        {
            EmpireQueue.Enqueue(new EmpireNotification
            {
                key = Key++,
                index = EmpireQueue.Count > 0 ? EmpireQueue.Peek().index + EmpireQueue.Count : 1,
                data = data
            });

            if (TotalCount == 1)
            {
                Dirty();
            }
        }
        private void EnqueueMarketplaceNotification(MarketplaceNotificationData data)
        {
            MarketplaceQueue.Enqueue(new MarketplaceNotification
            {
                key = Key++,
                index = MarketplaceQueue.Count > 0 ? MarketplaceQueue.Peek().index + MarketplaceQueue.Count : 1,
                data = data
            });

            if (TotalCount == 1)
            {
                Dirty();
            }
        }

        private struct RecipeNotification
        {
            public ulong key;
            public int index;
            public RecipeNotificationData data;

            public int id => data.id;
            public RecipeType type => data.type;
        }
        private enum RecipeType { Crafting, Construction, Paving }
        private struct RecipeNotificationData
        {
            public int id;
            public RecipeType type;
        }
        private struct EmpireNotification
        {
            public ulong key;
            public int index;
            public EmpireNotificationData data;

            public ulong entityId => data.entityId;
        }
        private struct EmpireNotificationData
        {
            public ulong entityId;
        }
        private struct MarketplaceNotification
        {
            public ulong key;
            public int index;
            public MarketplaceNotificationData data;

            public MarketplaceOrderType type => data.type;
            public int itemId => data.itemId;
            public ItemType itemType => (ItemType)data.itemType;
            public int quantity => data.quantity;
            public int remaining => data.remaining;
            public ulong claimEntityId => data.claimEntityId;
        }
        private enum MarketplaceOrderType { Buy, Sell }
        private struct MarketplaceNotificationData
        {
            public MarketplaceOrderType type;
            public int itemId;
            public int itemType;
            public int quantity;
            public int remaining;
            public ulong claimEntityId;
        }
    }

    [RishValueType]
    public struct RecipeNotificationsProps
    {
        public bool visible;
    }
}