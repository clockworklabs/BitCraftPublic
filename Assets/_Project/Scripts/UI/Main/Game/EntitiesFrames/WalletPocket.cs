using System;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class WalletPocket : RishElement<WalletPocketProps, WalletPocketState>, IMountingListener, IPropsListener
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

        void IPropsListener.PropsDidChange()
        {
            UpdateState();
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            if (Props.pocketType is not (UIPocketKey.Type.PlayerInventory or UIPocketKey.Type.Storage or UIPocketKey.Type.LootChest))
            {
                throw new UnityException("Illegal pocket type for InventoryPocket");
            }

            var itemId = Props.itemId;
            var quantity = State.quantity;
            var spriteAddress = ItemDesc.IconAssetNameParsed(itemId, 1);

            var frameStack = HStack.Create(
                gap: 2,
                className: new ClassName { "absolute-fill", "align-items-center", "px-3" },
                children: new Children
                {
                    Image.Create(className: "wallet-pocket-withdraw-button", spriteAddress: spriteAddress),
                    H6.Create(className:new ClassName
                    {
                        "themed", "text-azure", "flex-grow-1", "text-middle-left"
                    }, text: quantity.ToString()),
                });

            var frame = Selectable.Create(
                buttonType: ButtonType.Pocket,
                content: frameStack);

            var disabledFrame = frame;

            var badges = EntityBadges.None;
            if (State.locked)
            {
                badges |= EntityBadges.Locked;
            }

            var itemInstance = ItemInstance.Create(
                id: Props.itemId,
                quantity: State.quantity,
                durability: State.durability,
                ignoreItemList: true,
                selectable: true,
                badges: (ItemBadges)badges,
                buttonType: ButtonType.Pocket,
                primaryAction: State.primaryAction,
                showActionsInTooltip: true,
                action: State.quantity > 0 ? DefaultAction : null);

            return Pocket.Create(
                pocketKey: Props.pocketKey,
                frame: frame,
                draggedFrame: itemInstance,
                disabledFrame: disabledFrame,
                empty: State.quantity <= 0,
                canDrop: CanDrop,
                onDrop: OnDrop,
                onDropNowhere: OnDropNowhere);
        }

        private void OnInventoryUpdated(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
        {
            if (newValue.EntityId == Props.inventoryEntityId)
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

        private void UpdateState()
        {
            var inventory = InventoryState.Get(Props.inventoryEntityId);
            UpdateState(inventory?.Pockets[Props.pocketIndex]);
        }

        private void UpdateState(BitCraft.Spacetime.Pocket pocket)
        {
            var contents = pocket?.Contents;

            SetEntityId(Props.itemId);
            SetQuantity(contents?.Quantity ?? 0);
            SetDurability(contents is { Durability: not null } ? contents.Durability : null);
            SetLocked(contents != null && pocket.Locked);
            SetIsPrimarySlot(true);
            SetAllowedItemId(Props.itemId);
        }

        private void DefaultAction() => PocketActions.ExecuteDefaultAction(Props.pocketKey);
        private bool CanDrop(UIPocketKey other) => Props.canDrop?.Invoke(other) ?? false;
        private void OnDrop(UIPocketKey other) => Props.onDrop?.Invoke(other);
        private void OnDropNowhere() => Props.onDropNowhere?.Invoke();
    }

    [RishValueType]
    public struct WalletPocketProps
    {
        public UIPocketKey pocketKey;
        public int itemId;

        [IgnoreComparison]
        public Func<UIPocketKey, bool> canDrop;
        [IgnoreComparison]
        public Action<UIPocketKey> onDrop;
        [IgnoreComparison]
        public Action onDropNowhere;

        public ulong ownerId => pocketKey.ownerId;
        public ulong inventoryEntityId => pocketKey.inventoryEntityId;
        public int pocketIndex => pocketKey.index;
        public UIPocketKey.Type pocketType => pocketKey.type;
    }

    [RishValueType]
    public struct WalletPocketState
    {
        public int entityId;
        public int quantity;
        public int? durability;
        public bool locked;
        public bool isPrimarySlot;
        public RishString primaryAction;
        public int allowedItemId;
    }
}