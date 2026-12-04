#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(PlaceableValidator), Name = "Placeable Validator",
    Description = "Ensures Placeable terrain spawn constraints are valid.")]

public class PlaceableValidator : RootObjectValidator<Placeable>
{
    protected override void Validate(ValidationResult result)
    {
        if (!Value.spawnsOnLand && !Value.spawnsInWater)
        {
            result.AddError("Placeable must allow spawning on land or in water.");
        }

        if (Value.landElevationRange.x > Value.landElevationRange.y)
        {
            result.AddError("Placeable land elevation range min cannot be greater than max.");
        }

        if (Value.waterDepthRange.x > Value.waterDepthRange.y)
        {
            result.AddError("Placeable water depth range min cannot be greater than max.");
        }
    }
}
#endif