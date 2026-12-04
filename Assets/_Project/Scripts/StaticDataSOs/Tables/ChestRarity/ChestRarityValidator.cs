#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly:
    RegisterValidationRule(typeof(ChestRarityValidator), Name = "ChestRarity Validator",
        Description =
            "Ensures that each ChestRarity always has at least one possible outcome, and that all outcomes have a positive probability," +
            " and that there are no null outcomes.")]

public class ChestRarityValidator : RootObjectValidator<ChestRarity>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.possibilities == null || Value.possibilities.Count == 0)
        {
            result.AddError("ChestRarity must have at least one possible outcome.");
            return;
        }

        foreach (var p in Value.possibilities)
        {
            if (p.chance <= 0)
            {
                result.AddError("ChestRarity possibility must have a probability above 0.");
            }

            if (p.rarity == null)
            {
                result.AddError("ChestRarity possibility must have a non-null rarity.");
            }
        }
    }
}
#endif