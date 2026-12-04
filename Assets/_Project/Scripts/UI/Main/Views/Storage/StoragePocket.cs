using System;
using BitCraft.Spacetime;
using RishUI;
using System.Linq;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class StoragePocket : RishElement<StoragePocketProps>
    {
        protected override Element Render() => InventoryPocket.Create(
            pocketKey: Props.key,
            disabled: Props.disabled,
            canDrop: Sappy.CanDrop,
            onDrop: Sappy.OnDrop,
            onDropNowhere: Sappy.OnDropNowhere);

        [SapTarget]
        private bool CanDrop(UIPocketKey other)
        {
            if (other.type is UIPocketKey.Type.Equipment or UIPocketKey.Type.Toolbelt or UIPocketKey.Type.TradeSession)
            {
                return false;
            }

            //check allowed item ids 
            if (Props.key.IsCargo == other.IsCargo &&
                StorageUtils.TryGetAllowedItemIdForBuildingAtIndex(Props.ownerId, Props.index, out var allowedItemId))
            {
                var otherInventory = InventoryState.Get(other.inventoryEntityId);
                var itemId = otherInventory.Pockets[other.index].Contents.ItemId;
                return itemId == allowedItemId;
            }

            return Props.key.IsCargo == other.IsCargo;
        }

        [SapTarget]
        private void OnDrop(UIPocketKey other)
        {
            if (other.type == UIPocketKey.Type.LostItem)
            {
                // Find the origin lost item building - the closest to the player. Wish that info was part of the pocket.
                var recoveryChests = SpacetimeService.conn.Db.BuildingState.Iter().Where(b => b.Description.FulfillsFunction(BuildingCategory.RecoveryChest, 0)).ToList();
                recoveryChests.Sort((b1, b2) => LocationState.Get(b1.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates).CompareTo(LocationState.Get(b2.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates)));
                LocalPlayerAction.RetrieveLostItem(recoveryChests.First().EntityId, other.itemId, other.IsCargo, Props.key.inventoryEntityId, Props.key.index);
            }
            else
            {
                // TODO: It would be nice to not get the quantity like this
                var otherInventory = InventoryState.Get(other.inventoryEntityId);
                var otherQuantity = otherInventory.Pockets[other.index].Contents.Quantity;
                RequestManager.Shared.SwapPocketContents(other, Props.key, otherQuantity);
            }
        }

        [SapTarget]
        private void OnDropNowhere()
        {
            LocalPlayerAction.DropItems(Props.key);
        }
    }

    [RishValueType]
    public struct StoragePocketProps
    {
        public bool disabled;
        public ulong inventoryEntityId;
        public ulong ownerId;
        public int index;

        public UIPocketKey key => new()
        {
            inventoryEntityId = inventoryEntityId,
            index = index,
            itemId = InventoryState.Get(inventoryEntityId)?.Pockets[index].Contents?.ItemId ?? 0,
            ownerId = ownerId,
            type = UIPocketKey.Type.Storage
        };
    }
}