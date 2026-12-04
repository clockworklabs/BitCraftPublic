using BitCraft.Spacetime;
using BitCraft.UI.Randy;

public class AbilitySupplyClaim : AbilityPocketBase
{
    private ulong ClaimTotem { get; set; }

    public override string Title => "Supply Claim";

    public AbilitySupplyClaim(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        OnActiveClaimTotemChanged();
    }

    public override bool IsEnabled()
    {
        if (DroppedInventoryState.Get(OwningInventoryEntityId) != null)
        {
            // Supplying from a dropped inventory is not supported at the moment.
            return false;
        }

        if (ClaimTotem == 0)
        {
            // No selected claim
            return false;
        }

        if (!IsCargo)
        {
            // Only cargos can resupply
            return false;
        }

        if (SpacetimeService.conn.Db.BuildingRepairsDesc.CargoId.Find(ItemId) == null)
        {
            // Not a recharge item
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

        if (ClaimState.TryGetByOwnerBuilding(ClaimTotem, out var claim))
        {
            if (ClaimLocalState.TryGet(claim.EntityId, out var localClaim))
            {
                if (localClaim.Supplies >= claim.MaxSupplies)
                {
                    errorMessage = "Claim is already fully supplied";
                    return false;
                }
            }
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        if (IsCargo)
        {
            RequestManager.Shared.ResupplyClaim(ClaimTotem, OwningInventoryEntityId, PocketIndex);
        }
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

    private void OnActiveClaimTotemChanged()
    {
        ClaimTotem = ClaimInteriorModal.ActiveClaimTotemEntityId;
        OnUpdated?.Invoke();
    }

}