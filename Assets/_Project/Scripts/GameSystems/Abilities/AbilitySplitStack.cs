using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilitySplitStack : AbilityPocketBase
{
    public static event System.Action<UIPocketKey> OnAction;

    public override string Title => "Split Stack";

    public AbilitySplitStack(int pocketIndex, ulong owningInventoryEntityId, UIPocketKey.Type pocketType)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        PocketType = pocketType;
    }

    public override bool IsEnabled()
    {
        var inventory = InventoryState.Get(OwningInventoryEntityId);

        if (inventory == null)
        {
            return false;
        }

        //do not split in wallet
        if (OwningInventoryEntityId == Player.Local.Wallet.EntityId)
        {
            return false;
        }

        var pocketContent = inventory.GetPocketContents(PocketIndex);

        if (pocketContent == null)
        {
            return false;
        }

        return pocketContent.Quantity > 1;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This should not ever be printed as the IsEnabled() should filter out this option
            errorMessage = "You can't do that";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        var inventoryOwner = InventoryState.Get(OwningInventoryEntityId)?.OwnerEntityId ?? 0;
        OnAction?.Invoke(new UIPocketKey { index = PocketIndex, inventoryEntityId = OwningInventoryEntityId, itemId = ItemId, ownerId = inventoryOwner, type = PocketType });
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