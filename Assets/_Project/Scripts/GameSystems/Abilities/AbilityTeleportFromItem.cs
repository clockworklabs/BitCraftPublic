using BitCraft.Spacetime;

public class AbilityTeleportFromItem : AbilityPocketBase
{
    public override string Title => "Use";

    public AbilityTeleportFromItem(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (OwningInventoryEntityId != Player.Local.Inventory.EntityId)
        {
            // Not in player inventory
            return false;
        }

        if (IsCargo || TeleportItemDesc.Get(ItemId) == null)
        {
            // Not a teleport scroll
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This should not ever be printed as the IsEnabled() should filter out this option
            errorMessage = "You can't do that";
            return false;
        }

        if (!Player.Local.State.CanRead())
        {
            errorMessage = "You haven't learned to use this yet";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        // Disabled for now
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

}