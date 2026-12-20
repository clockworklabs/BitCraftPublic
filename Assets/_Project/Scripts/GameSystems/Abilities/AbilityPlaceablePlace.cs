using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using RishUI;
using RishUI.MemoryManagement;

public class AbilityPlaceablePlace : AbilityPocketBase
{
    private readonly PlaceablePlacementDesc _placeablePlacementDesc;
    private readonly PlaceableDesc _placeableDesc;
    private readonly bool _massPlace;

    public override string Title => _placeableDesc != null
        ? $"{{0}} {{1}}|~{(_massPlace ? "Mass Place" : "Place")}|~{_placeableDesc.Name}"
        : _massPlace ? "Mass Place" : "Place";

    public AbilityPlaceablePlace(int pocketIndex, ulong owningInventoryEntityId, bool massPlace = false)
    {
        _massPlace = massPlace;
        PocketIndex = pocketIndex;
        OwningInventoryEntityId = owningInventoryEntityId;
        _placeablePlacementDesc = GetPlaceablePlacementDesc();
        _placeableDesc = _placeablePlacementDesc != null ? SpacetimeService.conn.Db.PlaceableDesc.Id.Find(_placeablePlacementDesc.PlacedPlaceableId) : null;
    }

    public AbilityPlaceablePlace(int itemId)
    {
        ItemId = itemId;
        OwningInventoryEntityId = Player.Local.Inventory.EntityId;
        _placeablePlacementDesc = GetPlaceablePlacementDesc(itemId);
        _placeableDesc = _placeablePlacementDesc != null ? SpacetimeService.conn.Db.PlaceableDesc.Id.Find(_placeablePlacementDesc.PlacedPlaceableId) : null;
    }

    public override bool IsEnabled()
    {
        return _placeablePlacementDesc != null && (!_massPlace || _placeablePlacementDesc.MassPlaceable);
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "You can't do that";
            return false;
        }

        var playerState = Player.Local == null ? null : Player.Local.State;
        if (playerState == null)
        {
            errorMessage = "You can't do that";
            return false;
        }

        // Action-bar shortcuts require the input in the player's main inventory.
        // Pocket-based placement keeps its existing inventory access behavior.
        if (_itemId != 0 && Player.Local.Inventory.QuantityOf(ItemType.Item, ItemId) < _placeablePlacementDesc.InputItem.Quantity)
        {
            errorMessage = "You do not carry enough of this item";
            return false;
        }

        foreach (var requirement in _placeablePlacementDesc.LevelRequirements)
        {
            if (playerState.LevelInSkill(requirement.SkillId) < requirement.Level)
            {
                var skill = SkillDesc.Get(requirement.SkillId);
                errorMessage = SkillRequirementError(skill?.Name, requirement.Level);
                return false;
            }
        }

        if (_placeablePlacementDesc.ToolRequirements.Count > 0)
        {
            var toolRequirement = _placeablePlacementDesc.ToolRequirements[0];
            var toolType = ToolTypeDesc.Get(toolRequirement.ToolType);
            if (!playerState.HasToolLevel(toolType, toolRequirement.Level))
            {
                errorMessage = ToolRequirementError(toolType?.Name, toolRequirement.Level);
                return false;
            }
        }

        if (_placeablePlacementDesc.RequiredKnowledges.Any(id => !Discovery.AcquiredSecondaryKnowledge(id)))
        {
            errorMessage = "You don't have the knowledge required to place this";
            return false;
        }
        if (_placeablePlacementDesc.BlockingKnowledges.Count > 0 &&
            _placeablePlacementDesc.BlockingKnowledges.All(Discovery.AcquiredSecondaryKnowledge))
        {
            errorMessage = "You don't need to place this anymore";
            return false;
        }
        if (_massPlace)
        {
            foreach (var requirement in _placeablePlacementDesc.MassPlaceLevelRequirements ?? new())
            {
                if (playerState.LevelInSkill(requirement.SkillId) < requirement.Level)
                {
                    errorMessage = $"Requires {{0}} level {{1}} to mass place|~{SkillDesc.Get(requirement.SkillId)?.Name}|~{requirement.Level}";
                    return false;
                }
            }
            if (_placeablePlacementDesc.MassPlaceRequiredKnowledges?.Any(id => !Discovery.AcquiredSecondaryKnowledge(id)) == true)
            {
                errorMessage = "You don't have the knowledge required to mass place this";
                return false;
            }
        }

        errorMessage = null;
        return true;
    }

    protected override void Execute()
    {
        if (_itemId != 0)
        {
            LocalPlayerAction.PlacePlaceableAtFeet(_placeablePlacementDesc);
            return;
        }

        Player.Local.StopMove();
        ConstructionController.EnterPlacingMode();
        ConstructionController.BeginPlaceablePlacement(
            Player.Local.SmallHexTileCoordinates,
            _placeablePlacementDesc,
            _massPlace
        );
    }

    public override void RegisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate += InventoryState_OnUpdate;
        SpacetimeService.conn.Db.MountingState.OnInsert += MountingState_OnInsertOrDelete;
        SpacetimeService.conn.Db.MountingState.OnUpdate += MountingState_OnUpdate;
        SpacetimeService.conn.Db.MountingState.OnDelete += MountingState_OnInsertOrDelete;
    }

    public override void UnregisterEvents()
    {
        SpacetimeService.conn.Db.InventoryState.OnUpdate -= InventoryState_OnUpdate;
        SpacetimeService.conn.Db.MountingState.OnInsert -= MountingState_OnInsertOrDelete;
        SpacetimeService.conn.Db.MountingState.OnUpdate -= MountingState_OnUpdate;
        SpacetimeService.conn.Db.MountingState.OnDelete -= MountingState_OnInsertOrDelete;
    }

    private PlaceablePlacementDesc GetPlaceablePlacementDesc()
    {
        var itemStack = InventoryState.Get(OwningInventoryEntityId)?.GetPocketContents(PocketIndex);
        if (itemStack == null)
        {
            return null;
        }

        return GetPlaceablePlacementDesc(itemStack.ItemId, itemStack.ItemType);
    }

    public static PlaceablePlacementDesc GetPlaceablePlacementDesc(int itemId, ItemType itemType = ItemType.Item)
    {
        return SpacetimeService.conn.Db.PlaceablePlacementDesc.Iter().FirstOrDefault(x => x.InputItem.ItemType == itemType && x.InputItem.ItemId == itemId);
    }

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.PlaceablePlace(ItemId);
        spriteAsset = ItemDesc.Get(ItemId)?.IconAssetName;
        iconAsset = string.Empty;
        actionIconAsset = string.Empty;
        quantity = Player.Local.Inventory.QuantityOf(ItemType.Item, ItemId);
    }

    [RequiresManagedContext]
    public override Element ActionButtonContent(GameAction.VisualState visualState, bool active, float cooldown)
    {
        return GameAction.Create(
            visualState: visualState,
            desc: new AbilityType.PlaceablePlace(ItemId),
            interactable: true,
            active: active,
            count: Player.Local.Inventory.QuantityOf(ItemType.Item, ItemId),
            cooldown: cooldown);
    }

    private void InventoryState_OnUpdate(EventContext dbEvent, InventoryState oldValue, InventoryState newValue)
    {
        if (newValue.EntityId == OwningInventoryEntityId)
        {
            OnUpdated?.Invoke();
            RefreshUI?.Invoke();
        }
    }

    private void MountingState_OnInsertOrDelete(EventContext dbEvent, MountingState row)
    {
        if (row.EntityId == Player.LocalEntityId)
        {
            OnUpdated?.Invoke();
            RefreshUI?.Invoke();
        }
    }

    private void MountingState_OnUpdate(EventContext dbEvent, MountingState oldValue, MountingState newValue)
    {
        if (oldValue.EntityId == Player.LocalEntityId || newValue.EntityId == Player.LocalEntityId)
        {
            OnUpdated?.Invoke();
            RefreshUI?.Invoke();
        }
    }

    private static string SkillRequirementError(string skillName, int requiredLevel)
    {
        if (string.IsNullOrEmpty(skillName))
        {
            return "You don't meet the level requirements to place this";
        }

        return $"Requires {{0}} level {{1}} to place this|~{skillName}|~{requiredLevel}";
    }

    private static string ToolRequirementError(string toolName, int tier)
    {
        if (string.IsNullOrEmpty(toolName))
        {
            return "You don't have the required tool to place this";
        }

        if (tier > 1)
        {
            return $"Requires a Tier {{0}} {{1}} equipped to place this|~{tier}|~{toolName}";
        }

        return $"Requires a {{0}} equipped to place this|~{toolName}";
    }
}