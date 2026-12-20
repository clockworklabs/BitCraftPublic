using System.Linq;
using BitCraft;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using static BitCraft.UI.Randy.GameAction;

public class AbilityCustom : AbilityBase
{
    public override string Title => Description.AbilityName;
    protected override float ActivationRange
    {
        get
        {
            var range = Description.Range;
            if (range == 0f)
            {
                // Self-targeting
                return float.MaxValue;
            }

            var enemy = EnemyState.Get(TargetManager.TargetEntityId);
            if (enemy != null)
            {
                range += enemy.Description.Radius;
                range += 0.5f; // Player radius
            }
            return range;
        }
    }

    protected override FloatHexTile Target
    {
        get
        {
            if (Description.Range == 0f)
            {
                // Self-targeting
                return Player.Local.LocalFloatCoordinates;
            }

            var vem = MainSceneController.Shared.VisibleEntityManager;
            if (vem.GetEntityPosition(TargetManager.TargetEntityId, out var pos))
            {
                return FloatHexTile.FromPosition(pos, Player.Local.FloatCoordinates.Dimension);
            }
            // No Target? For now return player's own position
            return Player.Local.LocalFloatCoordinates;
        }
    }

    protected int AbilityCustomId;

    protected AbilityCustomDesc Description => SpacetimeService.conn.Db.AbilityCustomDesc.Id.Find(AbilityCustomId);

    protected AbilityType AbilityData => new AbilityType.Custom(AbilityCustomId);
    protected AbilityState AbilityState => AbilityState.Get(AbilityData);

    public AbilityCustom(int abilityCustomId)
    {
        AbilityCustomId = abilityCustomId;
    }

    public override bool IsEnabled()
    {
        if (Description == null)
        {
            // Not a custom ability
            return false;
        }

        return true;
    }

    public override bool Evaluate(out string errorMessage)
    {
        if (!IsEnabled())
        {
            errorMessage = "";
            return false;
        }

        if (TargetManager.TargetEntityId == 0 && Description.Range > 0f)
        {
            errorMessage = "No target";
            return false;
        }

        if (Player.Local.Stamina < Description.StaminaCost)
        {
            errorMessage = "Not enough stamina";
            return false;
        }

        if (HealthState.Get(Player.LocalEntityId).Health <= Description.HealthCost)
        {
            errorMessage = "Not enough health";
            return false;
        }

        if (!AbilityUnlockDesc.Evaluate(AbilityData, out errorMessage))
        {
            return false;
        }

        if (Description.RequiredBuffIds is { Count: > 0 })
        {
            var activeBuffState = Player.Local.ActiveBuffState;
            var hasRequiredBuff = activeBuffState != null && Description.RequiredBuffIds.Any(buffId => activeBuffState.BuffRemainingTime(buffId) != 0);
            if (!hasRequiredBuff)
            {
                var requiredBuffNames = Description.RequiredBuffIds
                    .Select(buffId => BuffDesc.Get(buffId))
                    .Where(buff => buff != null)
                    .Select(buff => buff.Description)
                    .ToList();
                errorMessage = requiredBuffNames.Count > 0
                    ? $"Requires one of: {{0}}|~{string.Join(", ", requiredBuffNames)}"
                    : "Required buff is not active";
                return false;
            }
        }

        if (Description.PerformProfessionHit)
        {
            if (Description.CastTime != 0f)
            {
                errorMessage = "Profession hit abilities must be instant";
                return false;
            }

            var professionActions = SpacetimeService.conn.Db.PlayerActionState.EntityId
                .Filter(Player.LocalEntityId)
                .Where(action =>
                    (action.ActionType == PlayerActionType.Craft ||
                     action.ActionType == PlayerActionType.Extract ||
                     action.ActionType == PlayerActionType.InteractPlaceable) &&
                    action.LastActionResult == PlayerActionResult.Success &&
                    !action.WasConsumed)
                .ToList();
            if (professionActions.Count == 0)
            {
                errorMessage = "Not currently crafting or gathering";
                return false;
            }
            if (professionActions.Count > 1)
            {
                errorMessage = "Multiple profession actions are active";
                return false;
            }

            var professionAction = professionActions[0];
            var recipeSkillId = professionAction.ActionType switch
            {
                PlayerActionType.Craft => CraftingRecipeDesc.Get(professionAction.RecipeId ?? 0)?.LevelRequirements.FirstOrDefault()?.SkillId,
                PlayerActionType.Extract => ExtractionRecipeDesc.Get(professionAction.RecipeId ?? 0)?.LevelRequirements.FirstOrDefault()?.SkillId,
                PlayerActionType.InteractPlaceable => PlaceableInteractionDesc.Get(professionAction.RecipeId ?? 0)?.LevelRequirements.FirstOrDefault()?.SkillId,
                _ => null
            };
            if (Description.ProfessionHitSkillId != (int)SkillType.Any && Description.ProfessionHitSkillId != recipeSkillId)
            {
                errorMessage = "This ability cannot be used with the current recipe's profession";
                return false;
            }
        }

        if (Description.InputItemStacks is { Count: > 0 })
        {
            var inventories = InventoryState.GetNearbyDeployableInventories(Player.Local)
                .Concat(new[] { Player.Local.Inventory, Player.Local.Wallet })
                .ToArray();
            foreach (var inputs in Description.InputItemStacks.GroupBy(stack => (stack.ItemType, stack.ItemId)))
            {
                var requiredQuantity = inputs.Sum(stack => stack.Quantity);
                var ownedQuantity = inventories.Sum(inventory => inventory.QuantityOf(inputs.Key.ItemType, inputs.Key.ItemId));
                if (ownedQuantity < requiredQuantity)
                {
                    var inputName = inputs.Key.ItemType == ItemType.Item
                        ? ItemDesc.Get(inputs.Key.ItemId)?.Name
                        : CargoDesc.Get(inputs.Key.ItemId)?.Name;
                    errorMessage = $"Requires {{0}} {{1}} (you have {{2}})|~{requiredQuantity}|~{inputName ?? "items"}|~{ownedQuantity}";
                    return false;
                }
            }
        }

        var abilityState = AbilityState.Get(AbilityData);
        if (abilityState != null)
        {
            var underCooldown = abilityState?.RemainingCooldownPercent(false) > 0f;
            if (underCooldown)
            {
                errorMessage = "Ability is under cooldown";
                return false;
            }
        }

        errorMessage = "";
        return true;
    }

    protected override void Execute()
    {
        // Update local timestamp until we can get the updated value from the server
        AbilityState?.ApplyLocalTimestamps(Description.Cooldown, Description.GlobalCooldown);

        // Trigger ability
        var target = Description.Range > 0f ? TargetManager.TargetEntityId : Player.LocalEntityId;
        RequestManager.Shared.ActivateCustomAbility(AbilityCustomId, target);
    }

    // No contextual for custom abilities actions, they can only live in the action bar

    #region ActionBar

    public override Element ActionButtonContent(VisualState visualState, bool active, float cooldown)
    {
        var interactable = Evaluate(out var _);
        var desc = Description;

        using (ManagedContext.New())
        {
            return DefaultAction.Create(
                visualState: visualState,
                id: desc.Id,
                spriteAddress: desc.IconPath,
                interactable: interactable,
                active: active,
                cooldown: cooldown);
        }
    }

    public override void ActionBarData(out AbilityType abilityType, out string spriteAsset, out string iconAsset, out string actionIconAsset, out int quantity)
    {
        abilityType = new AbilityType.Custom(AbilityCustomId);
        spriteAsset = Description.IconPath;
        iconAsset = string.Empty;
        actionIconAsset = string.Empty;
        quantity = 0;
    }

    #endregion
}
