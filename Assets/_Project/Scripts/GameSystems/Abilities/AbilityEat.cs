using BitCraft.Onboarding.New;
using BitCraft.Spacetime;

public class AbilityEat : AbilityPocketBase
{
    public override string Title => FoodDesc.IsThrowable(ItemId) ? "Throw" : "Eat";

    public AbilityEat(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        // ItemId is defined by PocketIndex and doesn't need to be set
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public AbilityEat(int itemId)
    {
        ItemId = itemId;
        // PocketIndex is defined by ItemId and doesn't need to be set
        OwningInventoryEntityId = Player.Local.Inventory.EntityId;
    }

    public override bool IsEnabled()
    {
        return OnboardingFeatures.IsEnabled(OnboardingFeatures.Feature.Eat) && FoodDesc.Get(ItemId) != null;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You haven't learned to eat yet";
            return false;
        }

        if (OwningInventoryEntityId != Player.Local.Inventory.EntityId)
        {
            errorMessage = "You do not carry this item";
            return false;
        }

        if (PocketIndex < 0)
        {
            errorMessage = "You no longer carry this item";
            return false;
        }

        var contents = Player.Local.State.Inventory.GetPocketContents(PocketIndex);
        if (contents == null || contents.Quantity <= 0)
        {
            errorMessage = "You do not carry this item";
            return false;
        }

        if (contents.ItemType == ItemType.Cargo || !FoodDesc.TryGet(contents.ItemId, out _))
        {
            errorMessage = "This is not edible";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        // Throwables (e.g. Snowball) are thrown at the mouse cursor; ThrowController sends the eat and the throw emote.
        if (FoodDesc.IsThrowable(ItemId))
        {
            ThrowController.ThrowAtCursor(ItemId);
            return;
        }

        SpacetimeService.conn.Reducers.Eat(new PlayerEatRequest { PocketIndex = PocketIndex });
    }


    #region Events

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        OnboardingFeatures.OnFeatureEnabled += OnOnboardingFeatureEnabled;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        OnboardingFeatures.OnFeatureEnabled -= OnOnboardingFeatureEnabled;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }
        // Inventory pocket containing item changed, which might change the results of the pocket display.
        // We need to notify the owning pocket to refresh its display.
        OnUpdated?.Invoke();
    }

    private void OnOnboardingFeatureEnabled(OnboardingFeatures.Feature feature)
    {
        if (feature == OnboardingFeatures.Feature.Eat)
        {
            // Eat Onboarding step changed, which allows the action.
            // We need to notify the UI to refresh its display.
            OnUpdated?.Invoke();
        }
    }

    #endregion

    #region ActionBar

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.Eat(ItemId);
        spriteAsset = ItemDesc.Get(ItemId).IconAssetName;
        iconAsset = string.Empty;
        actionIconAsset = string.Empty;
        quantity = Player.Local.Inventory.QuantityOf(ItemType.Item, ItemId);
    }

    public override void RegisterUICallbacks(System.Action refresh)
    {
        base.RegisterUICallbacks(refresh);
        SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
    }
    public override void UnregisterUICallbacks()
    {
        base.UnregisterUICallbacks();
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
    }

    private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
    {
        if (newRow.EntityId == Player.Local.Inventory.EntityId)
        {
            RefreshUI?.Invoke();
        }
    }

    #endregion
}