#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(BuildingFunctionValidator), Name = "BuildingFunction Validator", 
    Description = "Checks that allowedCargoPerSlot length is equal to the number of cargo slots.")]

public class BuildingFunctionValidator : ValueValidator<Building.Function>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.onlyCertainCargoAllowed &&
            (Value.allowedCargoPerSlot == null || Value.cargoSlots != Value.allowedCargoPerSlot.Count))
        {
            result.AddError("The number of entries in AllowedCargoPerSlot must equal the number of cargo slots. " +
                            "Each entry corresponds to a cargo slot.");
        }
    }
}
#endif
