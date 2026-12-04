
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;

public abstract class AbilityPocketBase : AbilityBase
{
    protected ulong OwningInventoryEntityId { get; set; }
    protected UIPocketKey.Type PocketType { get; set; }


    protected int _itemId;
    private int _pocketIndex;

    protected virtual int PocketIndex
    {
        get
        {
            if (_itemId != 0)
            {
                return FindPocketIndex(_itemId);
            }
            return _pocketIndex;
        }
        set
        {
            _pocketIndex = value;
        }
    }

    protected virtual int ItemId
    {
        get
        {
            if (_itemId != 0)
            {
                return _itemId;
            }

            var inv = InventoryState.Get(OwningInventoryEntityId);
            if (inv != null)
            {
                return PocketIndex >= 0 && PocketIndex < inv.Pockets.Count ? (inv.Pockets[PocketIndex].Contents?.ItemId ?? 0) : 0;
            }
            return 0;
        }
        set
        {
            _itemId = value;
        }
    }

    protected bool IsCargo => PocketIndex >= InventoryState.Get(OwningInventoryEntityId)?.CargoIndex;
    protected int FindPocketIndex(int itemId)
    {
        return Player.Local.State.Inventory.PocketIndexOf(new ItemStack(itemId, 1, ItemType.Item));
    }

}