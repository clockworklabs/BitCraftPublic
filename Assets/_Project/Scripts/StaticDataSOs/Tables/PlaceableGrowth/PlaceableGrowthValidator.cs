#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(PlaceableGrowthValidator), Name = "PlaceableGrowth Validator",
    Description = "Ensures placeable growth tables have a source placeable, valid timing, and weighted outcomes.")]

public class PlaceableGrowthValidator : RootObjectValidator<PlaceableGrowth>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.placeable == null)
        {
            result.AddError("PlaceableGrowth must define a source placeable.");
        }

        if (Value.outcomes == null || Value.outcomes.Count == 0)
        {
            result.AddError("PlaceableGrowth must have at least one outcome.");
            return;
        }

        if (Value.timeMax < Value.timeMin)
        {
            result.AddError("PlaceableGrowth timeMax must be greater than or equal to timeMin.");
        }

        foreach (var outcome in Value.outcomes)
        {
            if (outcome.probabilityWeight <= 0)
            {
                result.AddError("PlaceableGrowth outcome probability weights must be above 0.");
            }

            if (outcome.radius.y < outcome.radius.x)
            {
                result.AddError("PlaceableGrowth outcome radius max must be greater than or equal to radius min.");
            }
        }
    }
}
#endif