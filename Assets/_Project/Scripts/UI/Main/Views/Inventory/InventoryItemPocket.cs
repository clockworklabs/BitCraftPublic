using BitCraft.Combat;
using BitCraft.Spacetime;
using RishUI;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        public partial class InventoryItemPocket : RishElement<PlayerInventoryItemPocketProps>
        {
            protected override Element Render() => InventoryPocket.Create(
                pocketKey: Props.key,
                canDrop: CanDrop,
                onDrop: OnDrop,
                onDropNowhere: OnDropNowhere);

            private bool CanDrop(UIPocketKey other)
            {
                return !other.IsCargo;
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
                        {
                            LocalPlayerAction.PickUpItems(other.index, other.itemId, other.ownerId, false);
                        }
                        break;
                    case UIPocketKey.Type.LostItem:
                        {
                            // Find the origin lost item building - the closest to the player. Wish that info was part of the pocket.
                            var recoveryChests = SpacetimeService.conn.Db.BuildingState.Iter().Where(b => b.Description.FulfillsFunction(BuildingCategory.RecoveryChest, 0)).ToList();
                            recoveryChests.Sort((b1, b2) => LocationState.Get(b1.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates).CompareTo(LocationState.Get(b2.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates)));
                            LocalPlayerAction.RetrieveLostItem(recoveryChests.First().EntityId, other.itemId, other.IsCargo, Props.key.inventoryEntityId, Props.key.index);
                        }
                        break;
                    default:
                        {
                            // TODO: It would be nice to not get the quantity like this
                            var otherInventory = InventoryState.Get(other.inventoryEntityId);
                            var otherQuantity = otherInventory.Pockets[other.index].Contents?.Quantity ?? 0;

                            //must be same item id for wallet
                            if (other.IsWallet &&
                                (Props.key.GetContentsItemId() != 0 &&
                                 other.GetContentsItemId() != Props.key.GetContentsItemId()))
                            {
                                return;
                            }
                            RequestManager.Shared.SwapPocketContents(other, Props.key, otherQuantity);
                            break;
                        }
                }
            }

            private void OnDropNowhere() => LocalPlayerAction.DropItems(Props.key);
        }

        [RishValueType]
        public struct PlayerInventoryItemPocketProps
        {
            public int index;

            public UIPocketKey key => new()
            {
                inventoryEntityId = Player.Local.Inventory.EntityId,
                ownerId = Player.Local.EntityId,
                itemId = Player.Local.Inventory.Pockets[index].Contents?.ItemId ?? 0,
                index = index,
                type = UIPocketKey.Type.PlayerInventory
            };
        }
    }
}