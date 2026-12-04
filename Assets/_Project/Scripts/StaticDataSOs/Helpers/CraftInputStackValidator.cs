#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(CraftInputStackValidator), Name = "CraftInputStack Validator", 
    Description = "Gives errors if an input item stack in static data has 0 as the quantity, or refers to a null item or cargo.")]
public class CraftInputStackValidator : ValueValidator<InputStack>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.quantity <= 0)
        {
            result.AddError("This should be a positive number of items or cargo.");
        }
        if (Value.type == ItemType.Item && Value.item == null)
        {
            result.AddError("Cannot have a null item.");
        }
        if (Value.type == ItemType.Cargo && Value.cargo == null)
        {
            result.AddError("Cannot have a null cargo.");
        }
    }
}
#endif