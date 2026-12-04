using BitCraft.Spacetime;
using RishUI;
using System.Linq;

namespace BitCraft.UI.Randy
{
    public partial class InventoryModal
    {
        public partial class InventoryCargoPocket : RishElement<PlayerInventoryCargoPocketProps>
        {
            protected override Element Render() => InventoryPocket.Create(
                pocketKey: Props.key,
                canDrop: CanDrop,
                onDrop: OnDrop,
                onDropNowhere: OnDropNowhere);

            private static bool CanDrop(UIPocketKey other)
            {
                return other.IsCargo;
            }

            private void OnDrop(UIPocketKey other)
            {
                if (other.type == UIPocketKey.Type.LostItem)
                {
                    // Find the origin lost item building - the closest to the player. Wish that info was part of the pocket.
                    var recoveryChests = SpacetimeService.conn.Db.BuildingState.Iter().Where(b => b.Description.FulfillsFunction(BuildingCategory.RecoveryChest, 0)).ToList();
                    recoveryChests.Sort((b1, b2) => LocationState.Get(b1.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates).CompareTo(LocationState.Get(b2.EntityId).SmallHexTileCoordinates.DistanceTo(Player.Local.SmallHexTileCoordinates)));
                    LocalPlayerAction.RetrieveLostItem(recoveryChests.First().EntityId, other.itemId, other.IsCargo, Props.key.inventoryEntityId, Props.key.index);
                    return;
                }

                var otherInventory = InventoryState.Get(other.inventoryEntityId);
                var otherQuantity = otherInventory.Pockets[other.index].Contents.Quantity;
                RequestManager.Shared.SwapPocketContents(other, Props.key, otherQuantity);
            }

            private static void OnDropNowhere()
            {
                LocalPlayerAction.PlaceCargo(Player.Local.SmallHexTileCoordinates);
            }
        }

        [RishValueType]
        public struct PlayerInventoryCargoPocketProps
        {
            public UIPocketKey key => new()
            {
                inventoryEntityId = Player.Local.Inventory.EntityId,
                ownerId = Player.LocalEntityId,
                index = Player.Local.Inventory.CargoIndex,
                itemId = Player.Local.Inventory.FirstCargoId(),
                type = UIPocketKey.Type.PlayerInventory
            };
        }
    }
}