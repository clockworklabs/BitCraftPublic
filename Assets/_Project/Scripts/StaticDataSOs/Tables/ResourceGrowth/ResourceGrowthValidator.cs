#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(ResourceGrowthValidator), Name = "ResourceGrowth Validator",
    Description = "Ensures resource growth tables have valid timing, spawn chance, and radius settings.")]

public class ResourceGrowthValidator : RootObjectValidator<ResourceGrowth>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.resource == null)
        {
            result.AddError("ResourceGrowth must define a source resource.");
        }

        if (Value.timeMax < Value.timeMin)
        {
            result.AddError("ResourceGrowth timeMax must be greater than or equal to timeMin.");
        }

        if (Value.grownResource == null)
        {
            return;
        }

        if (Value.grownResourceChance < 0f || Value.grownResourceChance > 1f)
        {
            result.AddError("ResourceGrowth grown resource chance must be between 0 and 1.");
        }

        if (Value.grownResourceRadius.y < Value.grownResourceRadius.x)
        {
            result.AddError("ResourceGrowth grown resource radius max must be greater than or equal to radius min.");
        }
    }
}
#endif