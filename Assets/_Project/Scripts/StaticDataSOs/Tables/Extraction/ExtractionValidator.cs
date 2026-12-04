#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using Tool = BitCraft.StaticData.Tool;

[assembly:
    RegisterValidationRule(typeof(ExtractionValidator), Name = "Extraction Validator",
        Description =
            "Ensures that Extraction Recipes all have a valid target (cargo or resource).")]

public class ExtractionValidator : RootObjectValidator<Extraction>
{
    protected override void Validate(ValidationResult result)
    {
        if ((Value.target.type == Extraction.Target.Type.Cargo && Value.target.cargo == null) || 
            (Value.target.type == Extraction.Target.Type.Resource && Value.target.resource == null))
        {
            result.AddError("Cannot have a null target for Extraction recipe.");
        }
    }
}
#endif