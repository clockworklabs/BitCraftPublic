using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityTransferAll : AbilityPocketBase
{
    private ulong TargetInventoryEntityId { get; set; }

    public override string Title => "Transfer All";

    public AbilityTransferAll(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        TargetInventoryEntityId = UIState.GetFocusedInventories().FirstOrDefault(x => x != OwningInventoryEntityId);
    }

    public override bool IsEnabled()
    {
        if (!InventoryState.TryGet(OwningInventoryEntityId, out var sourceInventory) ||
            !InventoryState.TryGet(TargetInventoryEntityId, out var targetInventory) ||
            !sourceInventory.TryGetPocketContents(PocketIndex, out var sourcePocket) ||
            !AbilityTransfer.IsEnabled(sourcePocket.ItemId, targetInventory))
        {
            return false;
        }

        // The source inventory must have more than 1 stack of this Item
        if (sourceInventory.QuantityOf(sourcePocket) == sourcePocket.Quantity)
        {
            return false;
        }

        var isCargo = sourcePocket.ItemType == ItemType.Cargo;
        var sourcePocketCount = isCargo ? sourceInventory.CargoPocketCount : sourceInventory.ItemPocketCount;
        var targetPocketCount = isCargo ? targetInventory.CargoPocketCount : targetInventory.ItemPocketCount;

        //The source and target inventory must have multiple pockets of this type
        return sourcePocketCount > 1 && targetPocketCount > 1;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This should not ever be printed as the IsEnabled() should filter out this option
            errorMessage = "You can't do that";
            return false;
        }

        if (!InventoryState.Get(TargetInventoryEntityId).Fits(new ItemStack
        {
            ItemId = ItemId,
            Quantity = 1,
            ItemType = IsCargo ? ItemType.Cargo : ItemType.Item
        }))
        {
            errorMessage = "There's no free space";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        var fromPocket = new PocketKey
        {
            PocketIndex = PocketIndex,
            InventoryEntityId = OwningInventoryEntityId
        };
        RequestManager.Shared.ItemStackMoveAll(fromPocket, new PocketKey { InventoryEntityId = TargetInventoryEntityId });
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        UIState.OnFocusedInventoriesChanged += UIState_OnFocusedInventoriesChanged;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        UIState.OnFocusedInventoriesChanged -= UIState_OnFocusedInventoriesChanged;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != OwningInventoryEntityId)
        {
            return;
        }

        OnUpdated?.Invoke();
    }

    private void UIState_OnFocusedInventoriesChanged()
    {
        TargetInventoryEntityId = UIState.GetFocusedInventories().FirstOrDefault(x => x != OwningInventoryEntityId);
        OnUpdated?.Invoke();
    }
}