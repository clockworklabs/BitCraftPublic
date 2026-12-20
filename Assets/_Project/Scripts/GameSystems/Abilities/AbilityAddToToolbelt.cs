using BitCraft.Audio;
using BitCraft.Spacetime;
using System.Collections.Generic;

public class AbilityAddToToolbelt : AbilityPocketBase
{
    public override string Title => "Equip";

    /// <param name="pocketIndex">First pocket containing a matching itemId</param>
    /// <param name="itemId">Matching pocket in inventory</param>
    public AbilityAddToToolbelt(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public AbilityAddToToolbelt(int itemId)
    {
        ItemId = itemId;
        // PocketIndex is defined by ItemId and doesn't need to be set
        OwningInventoryEntityId = Player.Local.Inventory.EntityId;
    }

    public override bool IsEnabled()
    {
        if (OwningInventoryEntityId == Player.Local.Toolbelt.EntityId)
        {
            // Cannot equip a tool that's already equipped
            return false;
        }

        var isToolbeltItem = ToolDesc.IsTool(ItemId) || WeaponDesc.IsWeapon(ItemId);

        if (!isToolbeltItem)
        {
            // This option won't appear on items that can't be assigned to a toolbelt
            return false;
        }

        return true;
    }

    private int GetTargetPocketIndex()
    {
        if (WeaponDesc.TryGet(ItemId, out var weaponDesc) && !WeaponTypeDesc.Get(weaponDesc.WeaponType).Hunting)
        {
            return InventoryState.WeaponPocketIndex;   // Weapon is always the last pocket (unless it's a hunting tool)
        }
        return ToolDesc.ToolbeltPocketIndex(ItemId);
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This will be trimmed out from options and should not appear
            errorMessage = "You can't do that";
            return false;
        }

        if (PocketIndex == -1)
        {
            errorMessage = "You don't carry this item";
            return false;
        }

        int targetPocketIndex = GetTargetPocketIndex();

        var equipmentDesc = EquipmentDesc.Get(ItemId);
        if (equipmentDesc != null && equipmentDesc.LevelRequirement != null && equipmentDesc.LevelRequirement.Level != 0)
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

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        var sourcePocket = new PocketKey
        {
            InventoryEntityId = OwningInventoryEntityId,
            PocketIndex = PocketIndex,
        };

        var targetPocket = new PocketKey
        {
            InventoryEntityId = Player.Local.Toolbelt.EntityId,
            PocketIndex = GetTargetPocketIndex()
        };
        EventAudio.EquipAudio.OnSendToToolbelt();
        RequestManager.Shared.SwapPocketContents(sourcePocket, targetPocket, 1);
    }


    #region Events

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += OnInventoryUpdate;
        SpacetimeService.conn.Db.ExperienceState.OnUpdate += ExperienceState_OnUpdate;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= OnInventoryUpdate;
        SpacetimeService.conn.Db.ExperienceState.OnUpdate -= ExperienceState_OnUpdate;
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

    private void ExperienceState_OnUpdate(EventContext dbEvent, ExperienceState oldValue, ExperienceState newValue)
    {
        if (newValue.EntityId == Player.LocalEntityId)
        {
            // Refresh exp requirements to equip tools
            OnUpdated?.Invoke();
        }
    }

    #endregion
}