#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(PlaceablePlacementValidator), Name = "PlaceablePlacement Validator",
    Description = "Ensures placeable placement tables have a valid placeable, input item, and terrain constraints.")]

public class PlaceablePlacementValidator : RootObjectValidator<PlaceablePlacement>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.placedPlaceable == null)
        {
            result.AddError("PlaceablePlacement must define a placed placeable.");
        }

        if (Value.inputItem.quantity <= 0)
        {
            result.AddError("PlaceablePlacement input item quantity must be above 0.");
        }

        if (Value.inputItem.type == ItemType.Item && Value.inputItem.item == null)
        {
            result.AddError("PlaceablePlacement input item must reference an item.");
        }

        if (Value.inputItem.type == ItemType.Cargo && Value.inputItem.cargo == null)
        {
            result.AddError("PlaceablePlacement input item must reference a cargo.");
        }

        if (Value.requiredPavingTier < 0)
        {
            result.AddError("PlaceablePlacement requiredPavingTier cannot be negative.");
        }

        if (Value.requiredInteriorTier < -1)
        {
            result.AddError("PlaceablePlacement requiredInteriorTier must be -1 or higher.");
        }

        if (Value.acceptablePavements != null)
        {
            foreach (var pavement in Value.acceptablePavements)
            {
                if (pavement == null)
                {
                    result.AddError("PlaceablePlacement acceptable pavements must reference a pavement.");
                }
                else if (Value.requiredPavingTier > 0 && pavement.tier < Value.requiredPavingTier)
                {
                    result.AddError($"Acceptable pavement {pavement.DisplayName} does not meet the required paving tier.");
                }
            }
        }

        if (Value.acceptableRiverPlatforms != null)
        {
            foreach (var platform in Value.acceptableRiverPlatforms)
            {
                if (platform == null || platform.building == null)
                {
                    result.AddError("PlaceablePlacement acceptable river platforms must reference a floating platform with a building.");
                }
            }
        }

        if (Value.requiredClaimTier < 0)
        {
            result.AddError("PlaceablePlacement requiredClaimTier cannot be negative.");
        }

        if (Value.minDistanceToPlayerClaims < 0 ||
            Value.minDistanceToGroup < 0 ||
            Value.minDistanceToOtherPlaceables < 0 ||
            Value.minDistanceToExistingFootprints < 0 ||
            Value.maxDistanceToBuildings < 0)
        {
            result.AddError("PlaceablePlacement distance constraints cannot be negative.");
        }

        if (Value.massPlaceLevelRequirements != null)
        {
            foreach (var requirement in Value.massPlaceLevelRequirements)
            {
                if (!requirement.Valid || requirement.Level < 1)
                {
                    result.AddError("Mass Place level requirements must reference a skill and a positive level.");
                }
            }
        }
        if (Value.massPlaceRequiredKnowledges != null)
        {
            foreach (var knowledge in Value.massPlaceRequiredKnowledges)
            {
                if (knowledge == null)
                {
                    result.AddError("Mass Place knowledge requirements must reference a knowledge.");
                }
            }
        }

        if (Value.selfBuffs == null)
        {
            return;
        }

        foreach (var selfBuff in Value.selfBuffs)
        {
            if (selfBuff.buff == null)
            {
                result.AddError("PlaceablePlacement self buffs must reference a buff.");
            }

            if (selfBuff.chance < 0f || selfBuff.chance > 1f)
            {
                result.AddError("PlaceablePlacement self buff chances must be between 0 and 1.");
            }

            if (selfBuff.duration < 0)
            {
                result.AddError("PlaceablePlacement self buff durations cannot be negative.");
            }
        }
    }
}
#endif