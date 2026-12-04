using BitCraft.Audio;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityUnequip : AbilityPocketBase
{
    public override string Title => "Unequip";
    protected override int ItemId => EquipmentState.GetEquipmentSlots(Player.LocalEntityId, PresetIndex, true)?[PocketIndex]?.ItemId ?? 0;

    private int PresetIndex;

    public AbilityUnequip(int pocketIndex, UIPocketKey.Type pocketType, int presetIndex)
    {
        PocketIndex = pocketIndex;
        PocketType = pocketType;
        PresetIndex = presetIndex;
    }

    public override bool IsEnabled()
    {
        if (PocketType != UIPocketKey.Type.Equipment)
        {
            // Not equipped
            return false;
        }

        if (ItemId == 0)
        {
            // No item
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

        if (!Player.Local.ItemFitsIntoInventory(new ItemStack
        {
            ItemId = ItemId,
            Quantity = 1,
            ItemType = ItemType.Item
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
        if (EquipmentDesc.TryGet(ItemId, out var equipmentDesc))
        {
            EventAudio.EquipAudio.OnUnequip();
            RequestManager.Shared.PlayerRemoveEquipment(equipmentDesc.Slots[0], PresetIndex);
        }
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.EquipmentState.OnUpdate += EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate += EquipmentPresetState_OnUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.EquipmentState.OnUpdate -= EquipmentState_OnUpdate;
        SpacetimeService.conn.Db.EquipmentPresetState.OnUpdate -= EquipmentPresetState_OnUpdate;
    }

    private void EquipmentState_OnUpdate(EventContext context, EquipmentState oldRow, EquipmentState newRow)
    {
        if (newRow.EntityId != Player.LocalEntityId)
        {
            return;
        }
        OnUpdated?.Invoke();
    }

    private void EquipmentPresetState_OnUpdate(EventContext context, EquipmentPresetState oldRow, EquipmentPresetState newRow)
    {
        OnUpdated?.Invoke();
    }

}