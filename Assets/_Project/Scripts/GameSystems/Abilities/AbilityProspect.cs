using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI;
using RishUI.MemoryManagement;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using static BitCraft.UI.Randy.GameAction;

public class AbilityProspect : AbilityBase
{
    public override string Title => "Prospect";

    private int ProspectingId { get; set; }
    private ProspectingDesc ProspectingDesc => SpacetimeService.conn.Db.ProspectingDesc.Id.Find(ProspectingId);

    protected AbilityType AbilityData => new AbilityType.Prospecting(ProspectingId);

    public AbilityProspect(int prospectingId)
    {
        ProspectingId = prospectingId;
    }

    public override bool IsEnabled()
    {
        return ProspectingDesc != null;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You haven't learned to eat yet";
            return false;
        }

        if (Player.Local.IsSwimming)
        {
            errorMessage = "You can't prospect while swimming";
            return false;
        }

        if (!AbilityUnlockDesc.Evaluate(AbilityData, out errorMessage))
        {
            return false;
        }

        var desc = ProspectingDesc;

        var loc = Player.Local.LargeHexTileCoordinates;
        var terrainChunk = TerrainChunkState.Get(loc.ChunkCoordinates);
        var currentBiome = terrainChunk.GetBiome(loc.ToOffsetCoordinates());
        if (!desc.BiomeRequirements.Contains((int)currentBiome))
        {
            errorMessage = "Cannot prospect in this biome";
            return false;
        }

        foreach (var req in desc.EquipmentRequirements)
        {
            var isEquipped = false;
            var itemStack = new ItemStack { ItemId = req, ItemType = ItemType.Item, Quantity = 1 };
            isEquipped |= Player.Local.Toolbelt.Has(new List<ItemStack> { itemStack });
            isEquipped |= EquipmentState.ActiveEquipmentSlots(Player.LocalEntityId, true).FirstOrDefault(e => e.ItemId == req) != null;
            if (!isEquipped)
            {
                errorMessage = "You don't have the required equipment to prospect";
                return false;
            }
        }

        if (!Player.Local.Inventory.Has(desc.RequiredItemsToStart))
        {
            errorMessage = "You don't have the required items to start prospecting";
            return false;
        }

        if (!Player.Local.Inventory.Has(desc.ConsumedItemsByAbilityTrigger))
        {
            errorMessage = "You don't have the required items to prospect";
            return false;
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        Player.Local.StopMove();
        var prospecting = SpacetimeService.conn.Db.ProspectingState.EntityId.Find(Player.LocalEntityId);
        if (prospecting != null && prospecting.ProspectingId != ProspectingId)
        {
            // Starting a new prospecting, this requires client confirmation
            using (ManagedContext.New())
            {
                UIState.ShowTakeover(new SimpleTakeover
                {
                    title = "Warning",
                    message = "This will end you current prospecting. Are you sure?",
                    submitText = "Yes",
                    submitAction = () => RequestManager.Shared.Prospect(ProspectingId),
                    showCancel = true,
                    cancelText = "No",
                });
            }
        }
        else
        {
            RequestManager.Shared.Prospect(ProspectingId);
        }
    }

    #region Events

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        SpacetimeService.conn.Db.EquipmentState.OnUpdate += EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        SpacetimeService.conn.Db.EquipmentState.OnUpdate -= EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
    }

    private void OnInventoryUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId != Player.Local.Inventory.EntityId &&
            newValue.EntityId != Player.Local.Toolbelt.EntityId)
        {
            return;
        }
        // Inventory pocket containing item changed, which might change the results of the pocket display.
        // We need to notify the owning pocket to refresh its display.
        OnUpdated?.Invoke();
    }

    private void EquipmentState_OnUpdate(EventContext context, EquipmentState oldRow, EquipmentState newRow)
    {
        if (newRow.EntityId != Player.Local.EntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

    private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
    {
        OnUpdated?.Invoke();
    }


    #endregion

    #region ActionBar

    public override Element ActionButtonContent(VisualState visualState, bool active, float cooldown)
    {
        var interactable = Evaluate(out var _);
        int? count = null;
        if (ProspectingDesc.ConsumedItemsByAbilityTrigger != null && ProspectingDesc.ConsumedItemsByAbilityTrigger.Count > 0)
        {
            count = 0;
            var clonedInventory = Player.Local.Inventory.Clone();
            while (true)
            {
                if (!clonedInventory.Remove(ProspectingDesc.ConsumedItemsByAbilityTrigger))
                {
                    break;
                }
                count++;
            }
        }

        using (ManagedContext.New())
        {
            return DefaultAction.Create(
                visualState: visualState,
                id: ProspectingId,
                iconAddress: ProspectingDesc.IconAssetPath,
                actionIcon: SimplifiedIcons.Mining,
                interactable: interactable,
                active: active,
                cooldown: cooldown,
                count: count);
        }
    }

    public override void RegisterUICallbacks(System.Action refresh)
    {
        base.RegisterUICallbacks(refresh);
        SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
    }

    public override void UnregisterUICallbacks()
    {
        base.UnregisterUICallbacks();
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
        SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;
    }

    private void InventoryState_OnUpdate(EventContext context, InventoryState oldRow, InventoryState newRow)
    {
        if (newRow.EntityId == Player.Local.Inventory.EntityId)
        {
            RefreshUI?.Invoke();
        }
    }
    private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
    {
        if (newRow.EntityId == Player.LocalEntityId)
        {
            RefreshUI?.Invoke();
        }
    }
    #endregion
}