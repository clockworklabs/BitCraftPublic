using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilityFindTrades : AbilityPocketBase
{
    public override string Title => "Find Trades";

    public AbilityFindTrades(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public override bool IsEnabled()
    {
        if (IsCargo && !CargoDesc.TryGet(ItemId, out var cargoDesc))
        {
            return false;
        }

        if (!IsCargo && (ItemId == 1 || !ItemDesc.TryGet(ItemId, out var itemDesc)))
        {
            // Unfound item or hex coin (which don't have trades for)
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
        var searchText = string.Empty;
        if (IsCargo && CargoDesc.TryGet(ItemId, out var cargoDesc))
        {
            searchText = cargoDesc.Name;
        }
        else if (ItemDesc.TryGet(ItemId, out var itemDesc))
        {
            searchText = itemDesc.Name;
        }

        if (string.IsNullOrEmpty(searchText)) return;

        UIState.Open(ModalType.TradeFinder,
            new TradeFinderModalProps()
            {
                inputFilter = new ShopFilterData() { search = searchText }
            });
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