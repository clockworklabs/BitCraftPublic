#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using Tool = BitCraft.StaticData.Tool;

[assembly:
    RegisterValidationRule(typeof(ClothingValidator), Name = "Clothing Validator",
        Description =
            "Ensures that Clothings all have an associated Collectible")]

public class ClothingValidator : RootObjectValidator<Clothing>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.collectible == null)
        {
            result.AddError("Collectible cannot be null for Clothing.");
        }
    }
}
#endif