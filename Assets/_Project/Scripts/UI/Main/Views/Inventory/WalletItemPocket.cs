using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        public partial class WalletItemPocket : RishElement<WalletItemPocketProps>
        {
            protected override Element Render() => WalletPocket.Create(
                itemId: Props.itemId,
                pocketKey: Props.key,
                canDrop: CanDrop,
                onDrop: OnDrop,
                onDropNowhere: OnDropNowhere);

            private bool CanDrop(UIPocketKey other)
            {
                return other.GetContentsItemId() == Props.itemId;
            }

            private void OnDrop(UIPocketKey other)
            {
                switch (other.type)
                {
                    case UIPocketKey.Type.Equipment:
                        RequestManager.Shared.PlayerRemoveEquipment(EquipmentSlot.GetSlotType(other.index), Props.key, (int)other.inventoryEntityId);
                        break;
                    case UIPocketKey.Type.TradeSession:
                        RequestManager.Shared.PlayerRemoveItemFromTrade(other.index, other.ownerId);
                        break;
                    case UIPocketKey.Type.DroppedInventory:
                        LocalPlayerAction.PickUpItems(other.index, Props.itemId, other.ownerId, false);
                        break;
                    default:
                        {
                            // TODO: It would be nice to not get the quantity like this
                            var otherInventory = InventoryState.Get(other.inventoryEntityId);
                            var otherQuantity = otherInventory.Pockets[other.index].Contents.Quantity;
                            RequestManager.Shared.SwapPocketContents(other, Props.key, otherQuantity);
                            break;
                        }
                }
            }

            private void OnDropNowhere() => LocalPlayerAction.DropItems(Props.key);
        }

        [RishValueType]
        public struct WalletItemPocketProps
        {
            public int itemId;
            public int index;

            public UIPocketKey key => new()
            {
                inventoryEntityId = Player.Local.Wallet.EntityId,
                ownerId = Player.LocalEntityId,
                itemId = itemId,
                index = index,
                type = UIPocketKey.Type.PlayerInventory
            };
        }
    }
}