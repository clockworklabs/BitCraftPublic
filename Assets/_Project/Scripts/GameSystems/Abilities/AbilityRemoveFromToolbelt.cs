using BitCraft.Audio;
using BitCraft.Spacetime;

public class AbilityRemoveFromToolbelt : AbilityPocketBase
{
    public override string Title => "Unequip";

    /// <param name="pocketIndex">First pocket containing a matching itemId</param>
    /// <param name="itemId">Matching pocket in inventory</param>
    /// Note: We can't have two constructors using the same signature (int for pocketIndex or int for itemId)
    public AbilityRemoveFromToolbelt(int pocketIndex, ulong owningInventoryEntityId)
    {
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
    }

    public AbilityRemoveFromToolbelt(int itemId)
    {
        PocketIndex = FindPocketIndex(itemId);
        OwningInventoryEntityId = Player.Local.Toolbelt.EntityId;
    }

    public override bool IsEnabled()
    {
        if (OwningInventoryEntityId != Player.Local.Toolbelt.EntityId)
        {
            // Not on a toolbelt slot
            return false;
        }

        // The only other way we can't display this option is if there's no item on that slot.
        // Any item equipped on the toolbelt will definitely have the right type
        if (ItemId == 0 || PocketIndex < 0)
        {
            return false;
        }

        return true;
    }

    private int GetTargetPocketIndex()
    {
        return Player.Local.Inventory.GetFirstEmptyPocketIndex(false);
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            // This will be trimmed out from options and should not appear
            errorMessage = "You can't do that";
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
            InventoryEntityId = Player.Local.Toolbelt.EntityId,
            PocketIndex = PocketIndex,
        };

        var targetPocket = new PocketKey
        {
            InventoryEntityId = Player.Local.Inventory.EntityId,
            PocketIndex = GetTargetPocketIndex()
        };
        EventAudio.EquipAudio.OnSendFromToolbelt();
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
        if (newValue.EntityId != Player.Local.Toolbelt.EntityId)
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