#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly:
    RegisterValidationRule(typeof(PlaceableInteractionValidator), Name = "PlaceableInteraction Validator",
        Description = "Ensures placeable interactions have a valid target and destroy-spawn settings.")]

public class PlaceableInteractionValidator : RootObjectValidator<PlaceableInteraction>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.placeable == null)
        {
            result.AddError("PlaceableInteraction must define a placeable.");
        }

        if (Value.selfBuffs != null)
        {
            foreach (var selfBuff in Value.selfBuffs)
            {
                if (selfBuff.buff == null)
                {
                    result.AddError("PlaceableInteraction self buffs must reference a buff.");
                }

                if (selfBuff.chance < 0f || selfBuff.chance > 1f)
                {
                    result.AddError("PlaceableInteraction self buff chances must be between 0 and 1.");
                }

                if (selfBuff.duration < 0)
                {
                    result.AddError("PlaceableInteraction self buff durations cannot be negative.");
                }
            }
        }

        if (Value.onDestroyYieldItems != null)
        {
            foreach (var stack in Value.onDestroyYieldItems)
            {
                if (stack.quantity <= 0)
                {
                    result.AddError("PlaceableInteraction on-destroy yield quantities must be above 0.");
                }

                if (stack.type == ItemType.Item && stack.item == null)
                {
                    result.AddError("PlaceableInteraction on-destroy item yields must reference an item.");
                }
                else if (stack.type == ItemType.Cargo && stack.cargo == null)
                {
                    result.AddError("PlaceableInteraction on-destroy cargo yields must reference a cargo.");
                }
            }
        }

        if (Value.onDestroyOutcomes == null || Value.onDestroyOutcomes.Count == 0)
        {
            return;
        }

        foreach (var outcome in Value.onDestroyOutcomes)
        {
            if (outcome.probabilityWeight <= 0f)
            {
                result.AddError("PlaceableInteraction destroy outcome probability weights must be above 0.");
            }

            if (outcome.radius.y < outcome.radius.x)
            {
                result.AddError("PlaceableInteraction destroy outcome radius max must be greater than or equal to radius min.");
            }
        }
    }
}
#endif
