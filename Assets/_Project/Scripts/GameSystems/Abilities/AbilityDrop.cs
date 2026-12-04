using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityDrop : AbilityPocketBase
{
    public override string Title => "Drop";

    private bool IsInWallet => InventoryState.TryGet(OwningInventoryEntityId, out var inventoryState) && inventoryState.IsWallet;

    public AbilityDrop(int pocketIndex, ulong owningInventoryEntityId, UIPocketKey.Type pocketType)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        PocketType = pocketType;
    }

    public override bool IsEnabled()
    {
        if (DroppedInventoryState.Get(OwningInventoryEntityId) != null)
        {
            // Not available from dropped inventories
            return false;
        }
        if (IsInWallet)
        {
            // Not available from wallet
            return false;
        }
        if (PocketType == UIPocketKey.Type.Equipment)
        {
            if (EquipmentState.GetEquipmentSlots(Player.LocalEntityId, (int)OwningInventoryEntityId)[PocketIndex].ItemId == 0)
            {
                // Can't drop empty equipment slot
                return false;
            }
        }
        else
        {
            if (!InventoryState.TryGet(OwningInventoryEntityId, out var inventory) || inventory.GetPocketContents(PocketIndex) == null)
            {
                // No dropping from an empty pocket
                return false;
            }
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // this shouldn't be needed since the option won't be available
            errorMessage = "Action is not enabled";
            return false;
        }

        // We want the drop option to show, but not for it to be available for those other cases
        if (Player.Local.CurrentBuilding == null)
        {
            var deployable = Player.Local.Deployable;
            var coord = deployable != null ? deployable.Coordinates.ParentSmallTile : Player.Local.SmallHexTileCoordinates;
            if (FootprintTileState.HasFootprintType(coord, FootprintType.Hitbox))
            {
                errorMessage = "You can't drop items on this location";
                return false;
            }
        }
        else
        {
            errorMessage = "Cannot drop an item inside a building";
            return false;
        }

        errorMessage = null;
        return true;
    }

    public override ContextualEntry ToContextual()
    {
        // Not defaultable, but above all debug and cheat options
        return CreateContextual(priority: -500);
    }

    protected override void Execute()
    {
        if (Player.Local.IsMoving)
        {
            Player.Local.StopMove();
        }
        var pocketKey = new UIPocketKey
        {
            index = PocketIndex,
            inventoryEntityId = OwningInventoryEntityId,
            itemId = ItemId,
            ownerId = Player.LocalEntityId,
            type = PocketType,
        };
        RequestManager.Shared.PlayerDropItemsInPocket(pocketKey);
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        SpacetimeService.conn.Db.LocationState.OnUpdate += OnLocationUpdated;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        SpacetimeService.conn.Db.LocationState.OnUpdate -= OnLocationUpdated;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

    private void OnLocationUpdated(EventContext dbEvent, LocationState oldValue, LocationState newValue)
    {
        if (newValue.EntityId != InventoryState.Get(OwningInventoryEntityId)?.OwnerEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

    private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
    {
        if (newRow.EntityId != InventoryState.Get(OwningInventoryEntityId)?.OwnerEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }


}