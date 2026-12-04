#if ODIN_INSPECTOR
#if UNITY_EDITOR
using Sirenix.OdinInspector.Editor.Validation;

[assembly:
    RegisterValidationRule(typeof(BodyPartValidator), Name = "BodyPart Validator",
        Description = "Ensures that BodyPart material variants match the mesh submesh layout.")]

public class BodyPartValidator : RootObjectValidator<BodyPart>
{
    protected override void Validate(ValidationResult result)
    {
        foreach (var error in Value.GetConfigurationErrors())
        {
            result.AddError(error);
        }
    }
}
#endif
#endif