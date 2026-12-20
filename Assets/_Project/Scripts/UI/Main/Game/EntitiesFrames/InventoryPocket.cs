using System;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class InventoryPocket : RishElement<InventoryPocketProps, InventoryPocketState>, IMountingListener, IPropsListener<InventoryPocketProps>
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdated;

            PocketActions.OnRegistration.Add(Sappy.OnPocketRegistered);
            PocketActions.OnUnregistration.Add(Sappy.OnPocketUnregistered);
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdated;

            PocketActions.OnRegistration.Remove(Sappy.OnPocketRegistered);
            PocketActions.OnUnregistration.Remove(Sappy.OnPocketUnregistered);
        }

        void IPropsListener<InventoryPocketProps>.PropsDidChange(InventoryPocketProps? prev)
        {
            if (prev.HasValue && prev.Value.pocketKey.Equals(Props.pocketKey))
            {
                if (prev.Value.disabled && !Props.disabled)
                {
                    SetPrimaryAction(PocketActions.GetDefaultActionTitle(Props.pocketKey));
                }
                return;
            }

            var inventory = InventoryState.Get(Props.InventoryEntityId);
            UpdateState(inventory?.Pockets[Props.pocketIndex]);
        }
        void IPropsListener<InventoryPocketProps>.PropsWillChange() { }

        protected override Element Render()
        {
            if (Props.pocketType is not (UIPocketKey.Type.PlayerInventory or UIPocketKey.Type.Storage or UIPocketKey.Type.LootChest))
            {
                throw new UnityException("Illegal pocket type for InventoryPocket");
            }

            var badges = EntityBadges.None;
            if (State.locked)
            {
                badges |= EntityBadges.Locked;
            }

            var isCargo = Props.pocketKey.IsCargo;

            var frame = isCargo
                ? CargoInstance.Create(
                    id: State.entityId,
                    quantity: State.volume > 6000 ? new QuantityRange(State.quantity, State.quantity, State.volume / 6000) : new QuantityRange(State.quantity, State.quantity),
                    selectable: true,
                    badges: (CargoBadges)badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: State.primaryAction,
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction,
                    allowedItemId: State.allowedItemId)
                : ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    ignoreItemList: true,
                    selectable: true,
                    badges: (ItemBadges)badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: State.primaryAction,
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction);

            var disabledFrame = isCargo
                ? CargoInstance.Create(
                    id: State.entityId,
                    quantity: State.volume > 6000 ? new QuantityRange(State.quantity, State.quantity, State.volume / 6000) : new QuantityRange(State.quantity, State.quantity),
                    disabled: true,
                    badges: (CargoBadges)badges,
                    allowedItemId: State.allowedItemId)
                : ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    ignoreItemList: true,
                    disabled: true,
                    badges: (ItemBadges)badges);

            var hoveredFrame = isCargo
                ? CargoInstance.Create(
                    id: State.entityId,
                    quantity: State.volume > 6000 ? new QuantityRange(State.quantity, State.quantity, State.volume / 6000) : new QuantityRange(State.quantity, State.quantity),
                    selectable: true,
                    badges: (CargoBadges)badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: State.primaryAction,
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction,
                    allowedItemId: State.allowedItemId,
                    hovered: true)
                : ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    ignoreItemList: true,
                    selectable: true,
                    badges: (ItemBadges)badges,
                    buttonType: ButtonType.Pocket,
                    primaryAction: State.primaryAction,
                    showActionsInTooltip: true,
                    action: Sappy.DefaultAction,
                    hovered: true);

            return Pocket.Create(
                pocketKey: Props.pocketKey,
                frame: frame,
                hoveredFrame: hoveredFrame,
                disabled: Props.disabled || (State.allowedItemId != 0 && State.quantity <= 0),
                locked: State.locked,
                disabledFrame: disabledFrame,
                empty: State.entityId <= 0,
                canDrop: SappyProps.CanDrop,
                onDrop: SappyProps.OnDrop,
                onDropNowhere: SappyProps.OnDropNowhere);
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.EntityId == Props.InventoryEntityId)
            {
                UpdateState(newValue.Pockets[Props.pocketIndex]);
            }
        }

        [SapTarget]
        private void OnPocketRegistered(UIPocketKey pocketKey)
        {
            if (!RishUtils.MemCmp(pocketKey, Props.pocketKey))
            {
                return;
            }

            SetPrimaryAction(PocketActions.GetDefaultActionTitle(pocketKey));
        }
        [SapTarget]
        private void OnPocketUnregistered(UIPocketKey pocketKey)
        {
            if (!RishUtils.MemCmp(pocketKey, Props.pocketKey))
            {
                return;
            }

            SetPrimaryAction(string.Empty);
        }

        private void UpdateState(BitCraft.Spacetime.Pocket pocket)
        {
            var contents = pocket?.Contents;

            SetEntityId(contents?.ItemId ?? 0);
            SetQuantity(contents?.Quantity ?? 0);
            SetVolume(pocket.Volume);
            SetDurability(contents is { Durability: not null } ? contents.Durability : null);
            SetLocked(contents != null && pocket.Locked);
            SetIsPrimarySlot(true);
            SetAllowedItemId(StorageUtils.TryGetAllowedItemIdForBuildingAtIndex(Props.ownerId, Props.pocketIndex, out var tAllowedItemId)
                ? tAllowedItemId
                : 0);
        }

        [SapTarget]
        private void DefaultAction()
        {
            if (State.isEmpty) return;

            PocketActions.ExecuteDefaultAction(Props.pocketKey);
        }
    }

    [RishValueType]
    public struct InventoryPocketProps
    {
        public UIPocketKey pocketKey;
        public bool disabled;

        [IgnoreComparison]
        public Func<UIPocketKey, bool> canDrop;
        [IgnoreComparison]
        public Action<UIPocketKey> onDrop;
        [IgnoreComparison]
        public Action onDropNowhere;

        public ulong ownerId => pocketKey.ownerId;
        public ulong InventoryEntityId => pocketKey.inventoryEntityId;
        public int pocketIndex => pocketKey.index;
        public UIPocketKey.Type pocketType => pocketKey.type;
    }

    [RishValueType]
    public struct InventoryPocketState
    {
        public int entityId;
        public int quantity;
        public int volume;
        public int? durability;
        public bool locked;
        public bool isPrimarySlot;
        public RishString primaryAction;
        public int allowedItemId;

        public bool isEmpty => entityId <= 0 || quantity <= 0;
    }
}