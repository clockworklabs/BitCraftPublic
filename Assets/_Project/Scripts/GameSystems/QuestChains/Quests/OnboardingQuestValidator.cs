#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(OnboardingQuestValidator), Name = "OnboardingQuest Validator", 
    Description = "Gives errors if a quest has no mandatory tasks.")]
public class OnboardingQuestValidator : ValueValidator<Quest>
{
    protected override void Validate(ValidationResult result)
    {
        if (Value == null)
        {
            return;
        }
        
        if (Value.tasks == null || Value.tasks.Count(t => !t.Optional) == 0)
        {
            result.AddError("This quest requires at least one non-optional task.");
        }
    }
}
#endif