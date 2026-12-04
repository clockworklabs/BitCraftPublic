#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using Tool = BitCraft.StaticData.Tool;

[assembly:
    RegisterValidationRule(typeof(BuildingRepairsValidator), Name = "BuildingRepairs Validator",
        Description =
            "Ensures that BuildingRepairs all have an associated Cargo.")]

public class BuildingRepairsValidator : RootObjectValidator<BuildingRepairs>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.cargo == null)
        {
            result.AddError("Cargo cannot be null for BuildingRepairs.");
        }
    }
}
#endif