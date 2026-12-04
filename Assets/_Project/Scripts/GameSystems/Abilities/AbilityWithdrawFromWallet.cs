using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityWithdrawFromWallet : AbilityPocketBase
{
    public static event System.Action<UIPocketKey> OnAction;

    public override string Title => "Withdraw";

    public AbilityWithdrawFromWallet(ulong owningInventoryEntityId)
    {
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (OwningInventoryEntityId != Player.Local.Wallet.EntityId)
        {
            // Not the player's wallet
            return false;
        }

        var pocketContent = Player.Local.Wallet.GetPocketContents(0);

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
        OnAction?.Invoke(new UIPocketKey { index = 0, inventoryEntityId = Player.Local.Wallet.EntityId, itemId = 1, type = UIPocketKey.Type.PlayerInventory, ownerId = Player.LocalEntityId, });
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