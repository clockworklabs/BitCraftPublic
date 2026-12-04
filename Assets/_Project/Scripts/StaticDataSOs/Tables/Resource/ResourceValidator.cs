#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(ResourceValidator), Name = "Resource Validator",
    Description = "Checks that a Resource has a ResourceClump associated with it.")]
public class ResourceValidator : RootObjectValidator<Resource>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.landElevationRange.x > Value.landElevationRange.y)
        {
            result.AddError("Land elevation range min cannot be greater than max.");
        }

        if (Value.waterDepthRange.x > Value.waterDepthRange.y)
        {
            result.AddError("Water depth range min cannot be greater than max.");
        }

        if (Value.onDestroyBuildingOutcomes != null)
        {
            foreach (var outcome in Value.onDestroyBuildingOutcomes)
            {
                if (outcome.probabilityWeight <= 0)
                {
                    result.AddError("On-destroy building outcome probability weights must be above 0.");
                }

                if (outcome.radius.y < outcome.radius.x)
                {
                    result.AddError("On-destroy building outcome radius max must be greater than or equal to radius min.");
                }
            }
        }

        var hasClump = StaticDataCache<ResourceClump>.Get()
            .Any(c => c.placements.Any(p => p.resource == Value));

        if (hasClump)
        {
            return;
        }

        result.AddWarning("This Resource has no ResourceClump associated with it.")
            .WithFix("Generate ResourceClump", () =>
            {
                var newClump = ScriptableObject.CreateInstance<ResourceClump>();
                newClump.GenerateIdIfBad();
                newClump.clumpName = Value.DisplayName;
                newClump.placements =
                    new List<ResourceClump.Placement> { new() { resource = Value, } };
                newClump.SaveToFile();
                
                Selection.activeObject = newClump;
                EditorGUIUtility.PingObject(newClump);
            });
    }
}
#endif