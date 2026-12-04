#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(CraftingValidator), Name = "Crafting Validator", 
    Description = "Ensures that passive crafts give no exp, and that active crafts have a RecipePerformance.")]

public class CraftingValidator : RootObjectValidator<Crafting>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value.isPassive)
        {
            if (Value.experiencePerProgress.GetExperience() > 0)
            {
                result.AddError("A passive craft shouldn't give experience.");
            }
        }

        if (!Value.isPassive && (Value.recipePerformance == null || Value.recipePerformance.obj == null))
        {
            result.AddError("An active Craft requires a RecipePerformance.");
        }
    }
}
#endif