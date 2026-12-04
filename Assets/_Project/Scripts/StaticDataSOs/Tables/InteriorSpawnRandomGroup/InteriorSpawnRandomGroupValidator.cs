#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;

[assembly: RegisterValidationRule(typeof(InteriorSpawnRandomGroupValidator), Name = "Interior Spawn Random Group Validator",
    Description = "Ensures an InteriorSpawnRandomGroup contains valid resource clumps.")]
public class InteriorSpawnRandomGroupValidator : RootObjectValidator<InteriorSpawnRandomGroup>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.resourceClumps == null || Value.resourceClumps.Count == 0)
        {
            result.AddError("Interior spawn random groups must contain at least one resource clump.");
            return;
        }

        if (Value.resourceClumps.Contains(null))
        {
            result.AddError("Interior spawn random groups can't contain null resource clumps.");
        }
    }
}
#endif
