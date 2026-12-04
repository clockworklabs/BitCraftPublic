using System;
using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public struct UIPocketKey : IEquatable<UIPocketKey>
    {
        public enum Type { PlayerInventory, Storage, Equipment, TradeSession, Toolbelt, LootChest, DroppedInventory, LostItem, None }

        public ulong inventoryEntityId;
        public ulong ownerId;
        public int itemId;
        public int index;
        public bool? forceIsCargo;  // used for inventory-less pockets such as lost items
        public Type type;

        public static implicit operator PocketKey(UIPocketKey pocket) => new()
        {
            InventoryEntityId = pocket.inventoryEntityId,
            PocketIndex = pocket.index
        };

        public bool IsCargo => type is not (Type.None or Type.TradeSession) && (forceIsCargo.HasValue ? forceIsCargo.Value : (InventoryState.Get(inventoryEntityId)?.IsPocketCargo(index) ?? false));
        public bool IsWallet => type is not (Type.None or Type.TradeSession or Type.DroppedInventory) && (InventoryState.Get(inventoryEntityId)?.IsWallet ?? false);
        public bool IsHexCoin => !IsCargo && GetContentsItemId() == 1;

        // Helper function to split up equipment and inventory querying. When every item slot collection becomes an inventory, then this can be unified properly.
        public int GetContentsItemId()
        {
            switch (type)
            {
                case Type.Equipment:
                    {
                        var itemId = EquipmentState.GetEquipmentSlots(ownerId, (int)inventoryEntityId)?[index]?.ItemId ?? -1;
                        return itemId;
                    }
                case Type.DroppedInventory:
                case Type.PlayerInventory:
                case Type.Storage:
                    {
                        var contents = InventoryState.Get(inventoryEntityId)?.GetPocketContents(index);
                        return contents?.ItemId ?? 0;
                    }
                default:
                    return 0;
            }
        }

        public override string ToString()
        {
            return $"{{ inventoryEntityId: {inventoryEntityId}, ownerId: {ownerId} index: {index} type: {type} }}";
        }

        public bool Equals(UIPocketKey other)
        {
            return inventoryEntityId == other.inventoryEntityId && ownerId == other.ownerId && itemId == other.itemId && index == other.index && type == other.type;
        }

        public override bool Equals(object obj)
        {
            return obj is UIPocketKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(inventoryEntityId, ownerId, itemId, index, (int)type);
        }
    }
}