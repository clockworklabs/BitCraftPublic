using BitCraft.Spacetime;

public class AbilityPickUp : AbilityPocketBase
{
    public override string Title => IsCargo ?
        (CargoDesc.TryGet(ItemId, out var cargoDesc) ? $"Pick Up {{0}}|~{cargoDesc.Name}" : "Pick Up") :
        (ItemDesc.TryGet(ItemId, out var itemDesc) ? $"Pick Up {{0}}|~{itemDesc.Name}" : "Pick Up");

    public AbilityPickUp(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (DroppedInventoryState.Get(OwningInventoryEntityId) == null)
        {
            // Only allowed on dropped inventories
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

        if (IsCargo && Player.Local.Inventory.FirstCargoId() != 0)
        {
            errorMessage = "Already holding cargo";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        var owner = InventoryState.Get(OwningInventoryEntityId)?.OwnerEntityId ?? 0;
        LocalPlayerAction.PickUpItems(PocketIndex, ItemId, owner, false);
    }
}