using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    // TODO: Use Pocket
    public partial class TradePocket : RishElement<TradePocketProps, TradePocketState>, IMountingListener, IPropsListener
    {
        void IMountingListener.ElementDidMount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate += TradeSessionState_OnUpdate;
        }
        void IMountingListener.ElementWillUnmount()
        {
            SpacetimeService.conn.Db.TradeSessionState.OnUpdate -= TradeSessionState_OnUpdate;
        }

        void IPropsListener.PropsDidChange()
        {
            SetState(TradeSessionState.Get(Props.tradeSessionId));
        }
        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            var disabled = Props.isLocked || State.isBeingDragged;
            var badges = Props.isLocked ? ItemBadges.Locked : ItemBadges.None;

            var instance = Props.isCargo ?
                CargoInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    selectable: true,
                    disabled: disabled,
                    action: RemoveItem,
                    badges: (CargoBadges)badges
                    ) :
                ItemInstance.Create(
                    id: State.entityId,
                    quantity: State.quantity,
                    durability: State.durability,
                    selectable: !Props.isLocked,
                    disabled: disabled,
                    action: RemoveItem,
                    badges: badges);

            if (Props.ownerId != Player.LocalEntityId)
            {
                return instance;
            }

            var dropArea = DropArea<UIPocketKey>.Create(new DropAreaProps<UIPocketKey>
            {
                dropAction = OnDrop,
                canDropAction = CanDrop,
                content = instance
            });

            var uiPocketKey = new UIPocketKey
            {
                ownerId = Props.tradeSessionId,
                index = Props.index,
                itemId = InventoryState.GetByOwner(Player.LocalEntityId, State.inventoryIndex)?.Pockets[Props.index].Contents?.ItemId ?? 0,
                type = UIPocketKey.Type.TradeSession,
                inventoryEntityId = InventoryState.GetByOwner(Player.LocalEntityId, State.inventoryIndex)?.EntityId ?? 0,
            };

            var contextual = PocketContextual.Create(content: dropArea, pocketKey: uiPocketKey);

            return Draggable<UIPocketKey>.Create(new DraggableProps<UIPocketKey>
            {
                info = uiPocketKey,
                content = contextual,
                onDragAction = OnDragStart,
                onDropAction = OnDragEnd,
                draggedElement = ItemInstance.Create(
                        id: State.entityId,
                        quantity: State.quantity,
                        durability: State.durability,
                        badges: badges),
                dropNowhereAction = RemoveItem
            });
        }

        private void TradeSessionState_OnUpdate(EventContext dbEvent, TradeSessionState oldValue, TradeSessionState newValue)
        {
            if (newValue.EntityId == Props.tradeSessionId)
            {
                SetState(newValue);
            }
        }

        private void SetState(TradeSessionState tradeSessionState)
        {
            var offer = Props.ownerId == tradeSessionState.InitiatorEntityId ? tradeSessionState.InitiatorOffer : tradeSessionState.AcceptorOffer;
            var contents = offer[Props.index].Contents;

            SetEntityId(contents.ItemId);
            SetQuantity(contents.Quantity);
            SetDurability(contents is { Durability: not null } ? contents.Durability : null);
            SetInventoryIndex(offer[Props.index].InventoryIndex);
        }

        private bool CanDrop(UIPocketKey other)
        {
            if (Props.isLocked)
            {
                return false;
            }

            if (other.IsCargo != Props.isCargo)
            {
                return false;
            }

            switch (other.type)
            {
                case UIPocketKey.Type.PlayerInventory:
                    return other.ownerId == Props.ownerId;
                case UIPocketKey.Type.TradeSession:
                    return other.ownerId == Props.tradeSessionId;
                default:
                    return false;
            }
        }

        private void OnDrop(UIPocketKey other)
        {
            if (other.IsCargo != Props.isCargo)
            {
                return;
            }

            switch (other.type)
            {
                case UIPocketKey.Type.PlayerInventory:
                    if (State.entityId != 0)
                    {
                        RequestManager.Shared.PlayerRemoveItemFromTrade(Props.index, Props.tradeSessionId);
                    }

                    RequestManager.Shared.PlayerAddItemToTrade(Props.index, other.index,
                        InventoryState.Get(other.inventoryEntityId)?.InventoryIndex ?? 0, Props.tradeSessionId);
                    break;
                case UIPocketKey.Type.TradeSession:
                    RequestManager.Shared.PlayerSwapTradePockets(other.index, Props.index, Props.tradeSessionId);
                    break;
            }
        }

        private void OnDragStart() => SetIsBeingDragged(true);
        private void OnDragEnd() => SetIsBeingDragged(false);

        private void RemoveItem()
        {
            if (Props.ownerId == Player.LocalEntityId)
            {
                RequestManager.Shared.PlayerRemoveItemFromTrade(Props.index, Props.tradeSessionId);
            }
        }
    }

    [RishValueType]
    public struct TradePocketProps
    {
        public ulong tradeSessionId;
        public ulong ownerId;
        public int index;
        public bool isLocked;
        public bool isCargo;
    }

    [RishValueType]
    public struct TradePocketState
    {
        public int entityId;
        public int quantity;
        public int? durability;
        public bool isBeingDragged;
        public int inventoryIndex;
    }
}