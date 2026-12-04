using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;


namespace BitCraft.UI.Randy
{
    // TODO: Refactor this and all elements that return this.
    public partial class CharacterModal
    {
        public partial class Pocket : RishElement<CharacterModalPocketProps, CharacterModalPocketState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate += EquipmentState_OnUpdate;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;
                SpacetimeService.conn.Db.EquipmentState.OnUpdate -= EquipmentState_OnUpdate;
                SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.pocketType == UIPocketKey.Type.Equipment)
                {
                    UpdateState();
                }
                else
                {
                    var inventory = InventoryState.Get(Props.InventoryEntityId);
                    UpdateState(Props.index < 0 || inventory == null ? null : inventory.Pockets[Props.index]);
                }
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var badges = ItemBadges.None;
                if (State.locked)
                {
                    badges |= ItemBadges.Locked;
                }

                var frame = ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    selectable: true,
                    badges: badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: PocketActions.GetDefaultActionTitle(Props.pocketKey),
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction,
                    placeholderIcon: Props.placeholderIcon,
                    placeholderTooltipText: Props.placeholderTooltipText);

                if (Props.pocketKey.ownerId != Player.LocalEntityId)
                {
                    return frame;
                }

                var disabledFrame = ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    disabled: true,
                    selectable: false,
                    badges: badges,
                    placeholderIcon: Props.placeholderIcon,
                    placeholderTooltipText: Props.placeholderTooltipText);

                var hoveredFrame = ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    selectable: true,
                    badges: badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: PocketActions.GetDefaultActionTitle(Props.pocketKey),
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction,
                    placeholderIcon: Props.placeholderIcon,
                    placeholderTooltipText: Props.placeholderTooltipText,
                    hovered: true);

                return Image.Create(
                    className: new ClassName
                    {
                        "equipment-pocket-container",
                        "justify-content-center",
                        "align-items-center",
                        "themed",
                        "tint-paper"
                    },
                    spriteAddress: "UI/character-equipment-slot-container",
                    children: Randy.Pocket.Create(
                        pocketKey: Props.pocketKey,
                        frame: frame,
                        disabledFrame: disabledFrame,
                        hoveredFrame: hoveredFrame,
                        empty: State.entityId <= 0,
                        canDrop: Sappy.CanDrop,
                        onDrop: Sappy.OnDrop,
                        onDropNowhere: Sappy.OnDropNowhere));
            }

            private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
            {
                if (Props.pocketType == UIPocketKey.Type.Equipment && newValue.OwnerEntityId == Props.OwnerId)
                {
                    UpdateState();
                }
                else if (newValue.EntityId == Props.InventoryEntityId)
                {
                    UpdateState(Props.index < 0 ? null : newValue.Pockets[Props.index]);
                }
            }

            private void EquipmentState_OnUpdate(EventContext context, EquipmentState oldRow, EquipmentState newRow)
            {
                if (Props.pocketType != UIPocketKey.Type.Equipment)
                {
                    // Unrelated
                    return;
                }

                if (newRow.EntityId != Player.LocalEntityId)
                {
                    // Not this player equipment
                    return;
                }

                if (newRow.EquipmentSlots[Props.index].ItemId == oldRow.EquipmentSlots[Props.index].ItemId)
                {
                    // no change for this slot
                    return;
                }

                UpdateState();
            }

            private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
            {
                if (Props.pocketType != UIPocketKey.Type.Equipment)
                {
                    // Unrelated
                    return;
                }

                var slots = EquipmentState.GetEquipmentSlots(Props.OwnerId, (int)Props.InventoryEntityId, false);
                if (slots?[Props.index].ItemId == oldRow.EquipmentSlots[Props.index].ItemId)
                {
                    // no change for this slot
                    return;
                }

                UpdateState();
            }



            private void UpdateState()
            {
                var slot = EquipmentState.GetEquipmentSlots(Props.OwnerId, (int)Props.InventoryEntityId)?[Props.index];

                SetEntityId(slot?.ItemId ?? 0);
                SetQuantity(1);
                SetDurability(null);
                SetLocked(false);
            }

            private void UpdateState(BitCraft.Spacetime.Pocket pocket)
            {
                var contents = pocket?.Contents;

                var hasDurability = contents?.Item.Durability > 0 && contents.Durability.HasValue;

                SetEntityId(contents?.ItemId ?? 0);
                SetQuantity(contents?.Quantity ?? 0);
                SetDurability(contents?.Durability);
                SetLocked(contents != null && pocket.Locked);
            }

            [SapTarget]
            private void DefaultAction() => PocketActions.ExecuteDefaultAction(Props.pocketKey);
            [SapTarget]
            private bool CanDrop(UIPocketKey other) => Props.canDrop?.Invoke(other) ?? false;
            [SapTarget]
            private void OnDrop(UIPocketKey other) => Props.onDrop?.Invoke(other);
            [SapTarget]
            private void OnDropNowhere() => Props.onDropNowhere?.Invoke();
        }

        [RishValueType]
        public struct CharacterModalPocketProps
        {
            public UIPocketKey pocketKey;

            [IgnoreComparison]
            public Func<UIPocketKey, bool> canDrop;
            [IgnoreComparison]
            public Action<UIPocketKey> onDrop;
            [IgnoreComparison]
            public Action onDropNowhere;

            public RishString placeholderIcon;
            public RishString placeholderTooltipText;

            public ulong InventoryEntityId => pocketKey.inventoryEntityId;
            public ulong OwnerId => pocketKey.ownerId;
            public int index => pocketKey.index;
            public UIPocketKey.Type pocketType => pocketKey.type;
        }

        [RishValueType]
        public struct CharacterModalPocketState
        {
            public int entityId;
            public int quantity;
            public int? durability;
            public bool locked;
        }
    }
}