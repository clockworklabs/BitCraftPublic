#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;
using Sirenix.OdinValidator.Editor;
using System.Collections;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.StaticData;

[assembly:
    RegisterValidationRule(typeof(RecipePerformanceGlobalValidator), Name = "RecipePerformance Global Validator",
        Description =
            "Ensures that there are no duplicate IDs amongst RecipePerformance objects, and that " +
            "there are no clashes on the tuple (anim, tool, material) that defines each performance. " +
            "Also ensures that all RecipePerformances are added to the RecipePerformanceList.")]

public class RecipePerformanceGlobalValidator : GlobalValidator
{
    public override IEnumerable RunValidation(ValidationResult result)
    {
        StaticDataHelper.RefreshGlobals<RecipePerformance>();
        var performances = StaticDataHelper.LoadGlobals<RecipePerformance>();
        var rpList = StaticDataHelper.LoadGlobal<RecipePerformanceList>();

        // Check that the RecipePerformanceList correctly lists all RecipePerformances.
        var performanceListGood =
            performances.OrderBy(p => p.id).SequenceEqual(
                rpList.recipePerformances.OrderBy(p => p.id));
        if (!performanceListGood)
        {
            result.AddError(
                    "RecipePerformanceList is not correctly populated with all RecipePerformances. Regenerate the list.")
                .WithFix("Regenerate", () => rpList.Refresh())
                .SelectionObject = rpList;
        }

        // Check ID clashes.
        var clashingIdGroups = performances.GroupBy(p => p.id)
            .Where(g => g.Count() > 1);
        foreach (var g in clashingIdGroups)
        {
            var badElements = g.Skip(1);
            foreach (var p in badElements)
            {
                result.AddError($"RecipePerformance duplicate ID {p.id} detected. Regenerate this ID.")
                    .WithFix("Regenerate", () =>
                    {
                        p.Editor_GenerateIdIfBad();
                        EditorUtility.SetDirty(p);
                    })
                    .SelectionObject = p;
            }
        }
        
        // Check tuples.
        var clashingTuples = performances.GroupBy(p => (p.animationSet, p.material.obj, p.toolMeshType.obj))
            .Where(g => g.Count() > 1);
        foreach (var g in clashingTuples)
        {
            result.AddError(
                $"Two or more RecipePerformances have the same animation-material-tool tuple. The following " +
                $"performances are clashing: {(string.Join(", ", g.Select(p => p.name)))}. " +
                $"This needs to be manually resolved.")
                .SelectionObject = g.First();
        }

        return null;
    }
}
#endif