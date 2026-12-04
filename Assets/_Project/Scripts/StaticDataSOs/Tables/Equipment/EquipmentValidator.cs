#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(EquipmentValidator), Name = "Equipment Validator",
    Description = "Ensures equipment-authored buff proc data is valid.")]

public class EquipmentValidator : RootObjectValidator<Equipment>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.chancePerHit < 0f || Value.chancePerHit > 1f)
        {
            result.AddError("Equipment buff proc chance must be between 0 and 1.");
        }

        if (Value.chancePerHit > 0f && Value.buff == null)
        {
            result.AddError("Equipment with a proc chance must reference a buff.");
        }

        if (Value.buff == null && Value.chancePerHit != 0f)
        {
            result.AddError("Equipment without a buff must use a proc chance of 0.");
        }
    }
}
#endif