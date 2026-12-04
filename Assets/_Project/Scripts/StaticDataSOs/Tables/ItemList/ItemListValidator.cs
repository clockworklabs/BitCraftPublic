#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly:
    RegisterValidationRule(typeof(ItemListValidator), Name = "ItemList Validator",
        Description =
            "Ensures that item lists always have at least one possible outcome, and that all outcomes have a positive probability.")]

public class ItemListValidator : RootObjectValidator<ItemList>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.possibilities == null || Value.possibilities.Count == 0)
        {
            result.AddError("ItemList must have at least one possible outcome.");
            return;
        }

        foreach (var p in Value.possibilities)
        {
            if (p.probability <= 0)
            {
                result.AddError("ItemList possibility must have a probability above 0.");
            }
        }
    }
}
#endif