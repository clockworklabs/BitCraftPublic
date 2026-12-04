using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityTrade : AbilityPocketBase
{
    private ulong TradeSessionEntityId { get; set; }

    public override string Title => "Trade";

    public AbilityTrade(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        RefreshTradeSession();
    }

    public override bool IsEnabled()
    {
        if (TradeSessionEntityId == 0)
        {
            // Not in a trade
            return false;
        }

        if (OwningInventoryEntityId != Player.Local.Inventory.EntityId)
        {
            // Not in player inventory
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

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        RequestManager.Shared.PlayerAddItemToTrade(-1, PocketIndex,
           InventoryState.Get(OwningInventoryEntityId).InventoryIndex, TradeSessionEntityId);
    }

    public override void RegisterEvents()
    {
        UIState.OnInteriorsStateChanged += OnWindowsChanged;
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
    }

    public override void UnregisterEvents()
    {
        UIState.OnInteriorsStateChanged -= OnWindowsChanged;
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

    private void OnWindowsChanged()
    {
        RefreshTradeSession();
        OnUpdated?.Invoke();
    }

    private void RefreshTradeSession()
    {
        TradeSessionEntityId = 0;
        for (int i = 0, n = UIState.InteriorsCount; i < n; i++)
        {
            var entityId = UIState.GetInterior(i);
            if (!TradeSessionState.TryGet(entityId, out _))
            {
                continue;
            }

            TradeSessionEntityId = entityId;
        }
    }

}