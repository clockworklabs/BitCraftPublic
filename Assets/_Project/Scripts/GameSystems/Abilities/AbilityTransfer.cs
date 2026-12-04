using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System;
using System.Linq;

public class AbilityTransfer : AbilityPocketBase
{
    private ulong TargetInventoryEntityId { get; set; }
    public override string Title => "Transfer";

    public AbilityTransfer(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        TargetInventoryEntityId = UIState.GetFocusedInventories().FirstOrDefault(x => x != OwningInventoryEntityId);
    }

    public override bool IsEnabled() => IsEnabled(ItemId, InventoryState.Get(TargetInventoryEntityId));

    public static bool IsEnabled(int itemId, InventoryState targetInventory)
    {
        if (itemId == 0 || targetInventory == null)
        {
            return false;
        }

        if (targetInventory.IsRegionalBank)
        {
            return targetInventory.PlayerOwnerEntityId == Player.LocalEntityId;
        }

        var targetInventoryOwnerEntityId = targetInventory.OwnerEntityId;
        if (targetInventoryOwnerEntityId == 0) return false;

        // Don't allow transferring into dropped inventories and loot chests
        if (DroppedInventoryState.TryGet(targetInventoryOwnerEntityId, out _) ||
            LootChestState.TryGet(targetInventoryOwnerEntityId, out _))
        {
            return false;
        }

        // Barter stalls inventories can only be accessed by owners and co-owners
        if (BuildingState.TryGet(targetInventoryOwnerEntityId, out var building) &&
            building.Description.HasCategory(BuildingCategory.Barter) &&
            ClaimState.TryGet(building.ClaimEntityId, out var claim))
        {
            return claim.OwnerPlayerEntityId == Player.LocalEntityId || (claim.GetMemberEntry(Player.LocalEntityId)?.CoOwnerPermission ?? false);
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


    // Explanation:
    // We always store/withdraw the amount that 1 stack in the target pocket can hold.
    // Except when the inventory is full except one last slot, which is holding the same item but partial fill.
    protected override void Execute()
    {
        var fromPocket = new PocketKey
        {
            PocketIndex = PocketIndex,
            InventoryEntityId = OwningInventoryEntityId
        };

        // Ability modifiers
        if (HotkeysActions.IsHoldingShift)
        {
            RequestManager.Shared.ItemStackMoveAll(fromPocket, new PocketKey { InventoryEntityId = TargetInventoryEntityId });
            return;
        }
        else if (HotkeysActions.IsHoldingControl)
        {
            RequestManager.Shared.ItemStackMove(fromPocket, new PocketKey { InventoryEntityId = TargetInventoryEntityId }, 1);
            return;
        }

        var fromPocketItemStack = InventoryState.Get(OwningInventoryEntityId).GetPocketContents(PocketIndex);
        var volumePerQuantity = fromPocketItemStack.ItemType == ItemType.Item ? fromPocketItemStack.Item.Volume : fromPocketItemStack.Cargo.Volume;

        var targetInventory = InventoryState.Get(TargetInventoryEntityId);

        // Storing in a dropped inventory means dropping an item
        if (SpacetimeService.conn.Db.DroppedInventoryState.EntityId.Find(targetInventory.EntityId) != null)
        {
            RequestManager.Shared.PlayerDropItemsInPocket(fromPocket);
            return;
        }

        if (volumePerQuantity == 0)
        {
            // Handle case toPocket == null : Let the server handle it.
            // Handle case volumePerQuantity == 0 : Move all the stack. The pocket can store infinite amount ignoring the volume of the item.
            // Example : Hex Coins can be deposited for an infinite amount within a single pocket even if the pocket can only hold 6000 volumes.
            RequestManager.Shared.ItemStackMove(fromPocket, new PocketKey { InventoryEntityId = TargetInventoryEntityId });
        }
        else
        {
            var toPockets = fromPocketItemStack.ItemType == ItemType.Item ? targetInventory.GetItemPockets() : targetInventory.GetCargoPockets();
            var targetValidPockets = toPockets.Where(CanFitItem);
            var maxVolume = targetValidPockets.Count() == 0 ? 0 : targetValidPockets.Max(x => x.AvailableSpace); // Max() throws an exception when the list is empty.
            var maxQuantity = volumePerQuantity == 0 ? maxVolume : maxVolume / volumePerQuantity; // Note : We should not divide by zero as it will throw exceptions
            var moveQuantity = Math.Min(fromPocketItemStack.Quantity, maxQuantity);

            RequestManager.Shared.ItemStackMove(fromPocket, new PocketKey { InventoryEntityId = TargetInventoryEntityId }, moveQuantity);
        }

        // Using a local method to use in Where without a lambda expression to avoid memory allocation.
        bool CanFitItem(BitCraft.Spacetime.Pocket pocket)
        {
            // Test Max on empty array
            if (pocket.Contents == null)
            {
                return true;
            }

            return pocket.Contents.ItemId == fromPocketItemStack.ItemId;
        }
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
        if (newValue.EntityId == OwningInventoryEntityId)
        {
            OnUpdated?.Invoke();
        }
    }

    private void UIState_OnFocusedInventoriesChanged()
    {
        TargetInventoryEntityId = UIState.GetFocusedInventories().FirstOrDefault(x => x != OwningInventoryEntityId);
        OnUpdated?.Invoke();
    }
}