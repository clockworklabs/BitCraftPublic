#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(StackValidator), Name = "ItemStack Validator", 
    Description = "Gives errors if an item stack in static data has 0 as the quantity, or refers to a null item or cargo.")]
public class StackValidator : ValueValidator<Stack>
{
    public enum WarningLevel
    {
        Error, Warning, Ignore
    }

    public WarningLevel zeroQuantities;
    public WarningLevel negativeQuantities;
    public WarningLevel nullItemOrCargo;
    
    protected override void Validate(ValidationResult result)
    {
        if (Value.quantity == 0)
        {
            Warn(result, "Item quantity should be non-zero.", zeroQuantities);
        }
        if (Value.quantity < 0)
        {
            Warn(result, "This should be a positive number of items or cargo.", negativeQuantities);
        }
        if (Value.type == ItemType.Item && Value.item == null)
        {
            Warn(result, "Cannot have a null item.", nullItemOrCargo);
        }
        if (Value.type == ItemType.Cargo && Value.cargo == null)
        {
            Warn(result, "Cannot have a null cargo.", nullItemOrCargo);
        }
    }

    private void Warn(ValidationResult result, string message, WarningLevel level)
    {
        switch (level)
        {
            case WarningLevel.Error:
                result.AddError(message);
                break;
            
            case WarningLevel.Warning:
                result.AddWarning(message);
                break;
            
            case WarningLevel.Ignore:
                break;
        }
    }
}
#endif