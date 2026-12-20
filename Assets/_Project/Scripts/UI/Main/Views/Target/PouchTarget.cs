using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TargetHUD
    {
        public partial class PouchTarget : RishElement<PouchTargetProps, PouchTargetState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate += OnDroppedInventoryUpdate;
                SpacetimeService.conn.Db.DroppedInventoryState.OnDelete += OnDroppedInventoryDelete;
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.DroppedInventoryState.OnUpdate -= OnDroppedInventoryUpdate;
                SpacetimeService.conn.Db.DroppedInventoryState.OnDelete += OnDroppedInventoryDelete;
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(DroppedInventoryState.Get(Props.entityId));
                Setup(InventoryState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var count = State.count;
                if (count <= 0) return Element.Null;

                Element portrait;
                string name;
                if (count == 1)
                {
                    if (State.items.Count == 1)
                    {
                        var id = State.items[0];
                        portrait = ItemConcept.Create(id: id);
                        name = ItemDesc.Get(id)?.Name;
                    }
                    else
                    {
                        var id = State.cargos[0];
                        portrait = CargoConcept.Create(id: id);
                        name = CargoDesc.Get(id)?.Name;
                    }
                }
                else
                {
                    Tier tier = 0;
                    Rarity rarity = 0;
                    foreach (var itemId in State.items)
                    {
                        if (!ItemDesc.TryGet(itemId, out var item)) continue;

                        if (item.Tier > tier)
                        {
                            tier = item.Tier;
                        }
                        if ((int)item.Rarity > rarity)
                        {
                            rarity = item.Rarity;
                        }
                    }
                    foreach (var cargoId in State.cargos)
                    {
                        if (!CargoDesc.TryGet(cargoId, out var cargo)) continue;

                        if (cargo.Tier > tier)
                        {
                            tier = cargo.Tier;
                        }
                        if ((int)cargo.Rarity > rarity)
                        {
                            rarity = cargo.Rarity;
                        }
                    }

                    portrait = EntityFrame.Create(
                        size: EntityFrame.Size.Medium,
                        tier: tier,
                        rarity: rarity,
                        iconSpriteAddress: "UI/TargetPouchIcon");
                    name = "Item Pouch";
                }

                return AbstractTarget.Create(
                    entityId: Props.entityId,
                    portrait: ConceptPortrait.Create(conceptFrame: portrait),
                    name: $"{name}{(State.totalQuantity > 1 ? $"({State.totalQuantity})" : string.Empty)}",
                    progressBar: TimerBar.Create(startTimeMs: State.startTimeMs, duration: State.duration),
                    primaryInfo: State.ownerEntityId > 0 ? "Soon to be disowned" : "Soon to be despawned",
                    secondaryInfo1: State.ownerEntityId > 0
                        ? new PropertyProps
                        {
                            text = $"Owned by {{0}}|~{State.ownerUsername}"
                        }
                        : default);
            }

            private void OnDroppedInventoryUpdate(EventContext ctx, DroppedInventoryState oldValue, DroppedInventoryState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void OnDroppedInventoryDelete(EventContext context, DroppedInventoryState row)
            {
                if (row.EntityId != Props.entityId) return;
                SetItems(RishList<int>.Null);
                SetCargos(RishList<int>.Null);
            }

            private void OnInventoryUpdate(EventContext ctx, InventoryState oldValue, InventoryState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private async void Setup(DroppedInventoryState droppedInventory)
            {
                var ownerEntityId = droppedInventory.OwnerEntityId;
                SetOwnerEntityId(ownerEntityId);
                var (startMs, duration) = droppedInventory.StartMsAndTotalDurationSec();
                SetStartTimeMs(startMs);
                SetDuration(duration);

                if (ownerEntityId > 0)
                {
                    string username = null;
                    if (PlayerUsernameState.TryGet(ownerEntityId, out var usernameState))
                    {
                        username = usernameState.Username;
                    }
                    else
                    {
                        var results =
                            await SpacetimeService.global.Db.PlayerUsernameState.RemoteQuery(
                                $"WHERE entity_id = {ownerEntityId}");
                        if (results.Length > 0)
                        {
                            username = results[0].Username;
                        }
                        else
                        {
                            Debug.LogError($"Did not find PlayerState with id {ownerEntityId}");
                        }
                    }

                    SetOwnerUsername(username);
                }
            }

            private void Setup(InventoryState state)
            {
                using (ManagedContext.New())
                {
                    var items = new RishList<int>();
                    var cargos = new RishList<int>();
                    var totalQuantity = 0;
                    if (state != null)
                    {
                        foreach (var pocket in state.Pockets)
                        {
                            var itemStack = pocket.Contents;
                            if (itemStack != null && itemStack.Quantity > 0)
                            {
                                totalQuantity += itemStack.Quantity;
                                switch (itemStack.ItemType)
                                {
                                    case ItemType.Item:
                                        items.Add(itemStack.ItemId);
                                        break;
                                    case ItemType.Cargo:
                                        cargos.Add(itemStack.ItemId);
                                        break;
                                    default:
                                        throw new ArgumentOutOfRangeException();
                                }
                            }
                        }
                    }

                    SetItems(items);
                    SetCargos(cargos);
                    SetTotalQuantity(totalQuantity);
                }
            }
        }

        [RishValueType]
        public struct PouchTargetProps
        {
            public ulong entityId;
        }

        [RishValueType]
        public struct PouchTargetState
        {
            public RishList<int> items;
            public RishList<int> cargos;
            public int totalQuantity;

            public long startTimeMs;
            public float duration;
            public ulong ownerEntityId;
            public RishString ownerUsername;

            public int count => items.Count + cargos.Count;
        }
    }
}