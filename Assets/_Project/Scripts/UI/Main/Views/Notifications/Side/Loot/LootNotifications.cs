using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy
{
    public partial class LootNotifications : RishElement<LootNotificationsProps>, IMountingListener
    {
        private List<LootStack> Stacks { get; } = new();

        private List<ItemStack> _addedItems = new();

        private readonly Dictionary<ulong, EmpireDonationsGiftsLootProps> _empireDonationsGiftsLootPropsMap = new();

        private int ReservedPosition { get; set; } = -1;

        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate += OnVaultUpdate;
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert += EmpireNotificationState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate += EmpirePlayerLogState_OnUpdate;
            SpacetimeService.global.Db.PlayerShardState.OnUpdate += PlayerShardState_OnUpdate;
        }

        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            SpacetimeService.conn.Db.VaultState.OnUpdate -= OnVaultUpdate;
            SpacetimeService.global.Db.EmpireNotificationState.OnInsert -= EmpireNotificationState_OnInsert;
            SpacetimeService.global.Db.EmpirePlayerLogState.OnUpdate -= EmpirePlayerLogState_OnUpdate;

            Stacks.Clear();
            ReservedPosition = -1;

            _empireDonationsGiftsLootPropsMap.Clear();
        }

        protected override Element Render()
        {
            if (!Props.visible) return Element.Null;

            var offset = 0f;

            var children = new Children();
            for (int i = 0, n = Stacks.Count; i < n; i++)
            {
                var stack = Stacks[i];

                Element element;
                float size;
                switch (stack.type)
                {
                    case LootType.Item:
                        element = ItemLoot.Create(
                            itemId: (int)stack.elementId,
                            totalQuantity: stack.totalQuantity,
                            delta: stack.delta,
                            deployable: stack.deployable);
                        size = 94;
                        break;
                    case LootType.Cargo:
                        element = CargoLoot.Create(
                            cargoId: (int)stack.elementId,
                            totalQuantity: stack.totalQuantity,
                            delta: stack.delta,
                            deployable: stack.deployable);
                        size = 94;
                        break;
                    case LootType.Collectable:
                        element = NewCollectable.Create(collectibleId: (int)stack.elementId);
                        size = 200;
                        break;
                    case LootType.EmpireDonation:
                        element = _empireDonationsGiftsLootPropsMap.TryGetValue(stack.elementId, out var props)
                            ? EmpireDonationsGiftsLoot.Create(props)
                            : Element.Null;
                        size = 94;
                        break;
                    case LootType.HexiteShards:
                        element = HexiteShardsLoot.Create(
                            totalQuantity: stack.totalQuantity,
                            delta: stack.delta);
                        size = 94;
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }

                children.Add(Holder.Create(
                    key: stack.id,
                    id: stack.id,
                    position: i,
                    offset: offset,
                    content: element,
                    onExpiration: Sappy.Remove,
                    onPositionReserved: Sappy.OnReserved,
                    onPositionFreed: Sappy.OnFreed));

                offset += Spacer.V1().GetSizeInPixels() + size;
            }

            return Div.Create(
                name: "loot-notifications",
                className: "position-absolute",
                children: children);
        }

        [SapTarget]
        private void Remove(ulong id)
        {
            var index = Stacks.FindIndex(n => n.id == id);
            if (index >= 0)
            {
                if (ReservedPosition == index)
                {
                    ReservedPosition = -1;
                }
                var stack = Stacks[index];
                if (stack.type == LootType.EmpireDonation)
                {
                    _empireDonationsGiftsLootPropsMap.Remove(stack.elementId);
                }
                Stacks.RemoveAt(index);
                Dirty();
            }
        }

        [SapTarget]
        private void OnReserved(int position)
        {
            if (ReservedPosition >= 0)
            {
#if !BITCRAFT_PRODUCTION
                UnityEngine.Debug.LogError("We should free the previously reserved position first");
#endif
                return;
            }
            ReservedPosition = position;
        }

        [SapTarget]
        private void OnFreed(int position)
        {
            if (ReservedPosition != position)
            {
#if !BITCRAFT_PRODUCTION
                UnityEngine.Debug.LogError("Freeing wrong position");
#endif
                return;
            }
            ReservedPosition = -1;
        }

        private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            var isLocalPlayerInventory = newValue.OwnerEntityId == Player.LocalEntityId && (newValue.IsMainInventory || newValue.IsWallet);

            if (!isLocalPlayerInventory && SpacetimeService.conn.Db.DeployableStateV2.OwnerId.Filter(Player.LocalEntityId).All(x => x.EntityId != newValue.OwnerEntityId))
            {
                return;
            }

            if (!ShouldDisplayNotification_OnItemAddedToPlayerInventory(dbEvent)) return;

            if (!UserPrefs.ShowLootNotifications.Value) return;

            InventoryState.Added(oldValue, newValue, ref _addedItems);
            foreach (var stack in _addedItems)
            {
                AddNotification(new LootStack
                {
                    elementId = (ulong)stack.ItemId,
                    type = stack.ItemType == ItemType.Item ? LootType.Item : LootType.Cargo,
                    totalQuantity = newValue.QuantityOf(stack.ItemType, stack.ItemId),
                    delta = stack.Quantity,
                    deployable = !isLocalPlayerInventory
                });
            }
        }

        private bool ShouldDisplayNotification_OnItemAddedToPlayerInventory(EventContext dbEvent)
        {
            if (dbEvent.Event is Event<Reducer>.Reducer reducer)
            {
                return reducer.ReducerEvent.Reducer switch
                {
                    Reducer.ItemStackMove args => !InvalidSourcePocketToDisplayLootNotification(args.Request.FromPocket),
                    Reducer.ItemStackMoveAll args => !InvalidSourcePocketToDisplayLootNotification(args.Request.FromPocket),
                    Reducer.PocketSwapContents args => !InvalidSourcePocketToDisplayLootNotification(args.Request.FromPocket),
                    _ => true
                };
            }

            return true;
        }

        private bool InvalidSourcePocketToDisplayLootNotification(PocketKey sourcePocket)
        {
            //do not display loot notification if moving from player inventory to player inventory
            return !InventoryState.TryGet(sourcePocket.InventoryEntityId, out var sourceInventory) ||
                   sourceInventory.OwnerEntityId == Player.LocalEntityId ||

                   //do not display loot notification if moving from player-owned deployable to player inventory
                   DeployableStateV2.TryGet(sourceInventory.OwnerEntityId, out var deployableState) &&
                   deployableState.OwnerId == Player.LocalEntityId;
        }

        private void OnVaultUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            var oldCollectibles = oldValue.Collectibles;
            var newCollectibles = newValue.Collectibles;
            foreach (var newCollectible in newCollectibles)
            {
                var found = false;
                foreach (var oldCollectible in oldCollectibles)
                {
                    if (oldCollectible.Id == newCollectible.Id && oldCollectible.Count == newCollectible.Count)
                    {
                        found = true;
                        break;
                    }
                }

                if (!found)
                {
                    AddNotification(new LootStack
                    {
                        elementId = (ulong)newCollectible.Id,
                        type = LootType.Collectable
                    });
                }
            }
        }

        private void EmpirePlayerLogState_OnUpdate(Global.EventContext dbEvent, Global.EmpirePlayerLogState oldValue, Global.EmpirePlayerLogState newValue)
        {
            if (dbEvent == null || (dbEvent.Event is Event<Global.Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is not Global.Reducer.SignIn))
            {
                return;
            }
            if (newValue.EntityId != Player.LocalEntityId) return;

            var notifications = SpacetimeService.global.Db.EmpireNotificationState.EmpireEntityId.Filter(newValue.EmpireEntityId)
                                                       .Where(n =>
                                                           n.EntityId > oldValue.LastViewed &&
                                                           EmpireNotificationUtilities.DisplayEmpireEventSideNotification_Loot(n) &&
                                                           SpacetimeService.conn.Db.EmpireNotificationDesc.Iter().Where(end => (int)end.NotificationType == (int)n.NotificationType).FirstOrDefault().ShowOnLogin).ToList();
            if (!notifications.Any()) return;
            notifications.Sort((n1, n2) => n1.EntityId.CompareTo(n2.EntityId));
            foreach (var notification in notifications)
            {
                AddEmpireDonationNotification(notification);
            }
        }

        private void PlayerShardState_OnUpdate(Global.EventContext context, Global.PlayerShardState oldRow, Global.PlayerShardState newRow)
        {
            if (newRow.EntityId == Player.LocalEntityId && oldRow.Shards != newRow.Shards)
            {
                AddNotification(new LootStack
                {
                    type = LootType.HexiteShards,
                    totalQuantity = (int)newRow.Shards,
                    delta = (int)(newRow.Shards - oldRow.Shards)
                });
            }
        }

        private void EmpireNotificationState_OnInsert(Global.EventContext dbEvent, Global.EmpireNotificationState insertedValue)
        {
            if (dbEvent == null || (dbEvent.Event is Event<Global.Reducer>.Reducer reducer && reducer.ReducerEvent.Reducer is Global.Reducer.SignIn))
            {
                return;
            }
            if (!EmpireNotificationUtilities.DisplayEmpireEventSideNotification_Loot(insertedValue)) return;
            AddEmpireDonationNotification(insertedValue);
        }

        private async void AddEmpireDonationNotification(Global.EmpireNotificationState notificationState)
        {
            var username = EmpireNotificationUtilities.GetEmpireNotificationUserName(notificationState);
            var props = new EmpireDonationsGiftsLootProps
            {
                username = username,
                text = EmpireNotificationUtilities.GetEmpireDonationText(notificationState.NotificationType, username),
                amount = EmpireNotificationUtilities.GetEmpireNotificationAmount(notificationState),
                showPortrait = EmpireNotificationUtilities.ShouldDisplayPlayerPortrait(notificationState.NotificationType)
            };

            _empireDonationsGiftsLootPropsMap.TryAdd(notificationState.EntityId, props);
            AddNotification(new LootStack
            {
                type = LootType.EmpireDonation,
                elementId = notificationState.EntityId
            });
        }

        private void AddNotification(LootStack stack)
        {
            var latestIndex = Stacks.Count > 1 && Stacks[1].id > Stacks[0].id ? 1 : 0;
            ulong latestId;
            if (Stacks.Count > latestIndex)
            {
                var latest = Stacks[latestIndex];
                if (stack.type == LootType.Item &&
                    latest.type == LootType.Item &&
                    latest.elementId == stack.elementId &&
                    latest.deployable == stack.deployable)
                {
                    latest = new LootStack
                    {
                        id = latest.id,
                        elementId = stack.elementId,
                        type = LootType.Item,
                        totalQuantity = stack.totalQuantity,
                        delta = latest.delta + stack.delta,
                        deployable = stack.deployable
                    };

                    Stacks[latestIndex] = latest;

                    Dirty();
                    return;
                }

                latestId = latest.id;
            }
            else
            {
                latestId = 0;
            }

            stack.id = latestId + 1;
            Stacks.Insert(0, stack);

            if (ReservedPosition >= 0)
            {
                var nextIndex = ReservedPosition + 1;
                if (Stacks.Count > nextIndex)
                {
                    (Stacks[ReservedPosition], Stacks[nextIndex]) = (Stacks[nextIndex], Stacks[ReservedPosition]);
                }
                else
                {
                    ReservedPosition = -1;
                }
            }

            Dirty();
        }

        private enum LootType { Item, Cargo, Collectable, EmpireDonation, HexiteShards }
        private struct LootStack
        {
            public ulong id;
            public ulong elementId;
            public LootType type;
            public int totalQuantity;
            public int delta;
            public bool deployable;
        }
    }

    [RishValueType]
    public struct LootNotificationsProps
    {
        public bool visible;
    }
}