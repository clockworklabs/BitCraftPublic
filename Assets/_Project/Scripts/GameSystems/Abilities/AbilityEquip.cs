using BitCraft.Audio;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using System.Linq;

public class AbilityEquip : AbilityPocketBase
{
    public override string Title => "Equip";

    private int PresetIndex => CharacterEquipmentTab.InspectingPresetIndex >= 0 ? CharacterEquipmentTab.InspectingPresetIndex : EquipmentPresetState.GetActiveIndex(Player.LocalEntityId);

    public AbilityEquip(int pocketIndex, ulong owningInventoryEntityId, UIPocketKey.Type pocketType)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        PocketType = pocketType;
    }

    public AbilityEquip(int itemId)
    {
        ItemId = itemId;
        // PocketIndex is defined by ItemId and doesn't need to be set
        OwningInventoryEntityId = Player.Local.Inventory.EntityId;
    }


    public override bool IsEnabled()
    {
        if (ItemId == 0)
        {
            // No item
            return false;
        }

        if (PocketType == UIPocketKey.Type.Equipment)
        {
            // Already equipped
            return false;
        }

        if (IsCargo)
        {
            // Cargos can't be equipped.
            return false;
        }

        if (DroppedInventoryState.Get(OwningInventoryEntityId) != null)
        {
            // Cannot equip from dropped inventory in case it results in an item swap
            return false;
        }

        var isEquipable = false;
        if (EquipmentDesc.TryGet(ItemId, out var equipmentDesc) && equipmentDesc.Slots.Count > 0)
        {
            isEquipable = equipmentDesc.Slots[0] != EquipmentSlotType.MainHand &&
                          equipmentDesc.Slots[0] != EquipmentSlotType.OffHand &&
                          equipmentDesc.Slots[0] != EquipmentSlotType.None;
        }

        if (!isEquipable)
        {
            // Not equipment.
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

        if (PocketIndex == -1)
        {
            errorMessage = "You don't carry this item";
            return false;
        }

        if (EquipmentDesc.TryGet(ItemId, out var equipmentDesc))
        {
            if (equipmentDesc.LevelRequirement != null && equipmentDesc.LevelRequirement.Level != 0)
            {
                var failsRequirements = !equipmentDesc.MeetsLevelRequirement();
                if (failsRequirements)
                {
                    var requiredSkillLevel = equipmentDesc.LevelRequirement.Level;
                    var requiredSkillId = equipmentDesc.LevelRequirement.SkillId;
                    var requiredSkillName = requiredSkillId == (int)SkillType.Any ? "any skill" : SkillDesc.Get(requiredSkillId).Name;
                    errorMessage = $"You need to be level {{0}} in {{1}}|~{requiredSkillLevel}|~{requiredSkillName}";
                    return false;
                }
            }
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        EventAudio.EquipAudio.OnEquip();
        RequestManager.Shared.PlayerAddEquipment(new PocketKey { InventoryEntityId = OwningInventoryEntityId, PocketIndex = PocketIndex }, PresetIndex);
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