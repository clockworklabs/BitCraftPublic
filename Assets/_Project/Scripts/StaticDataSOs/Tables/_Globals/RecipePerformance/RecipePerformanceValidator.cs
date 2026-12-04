#if UNITY_EDITOR && ODIN_INSPECTOR
using BitCraft.StaticData;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly: RegisterValidationRule(typeof(RecipePerformanceValidator), Name = "RecipePerformance Validator", 
    Description = "Checks that RecipePerformance filenames match their naming convention.")]

public class RecipePerformanceValidator : RootObjectValidator<RecipePerformance>
{
    protected override void Validate(ValidationResult result)
    {
        var path = AssetDatabase.GetAssetPath(Value);
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        var expectedName = Value.DetermineFileName();
        if (Value.name != expectedName)
        {
            result.AddWarning(
                    $"RecipePerformance does not match its expected name: {Value.name} -> should be {expectedName}")
                .WithFix("Rename", () =>
                {
                    Value.name = expectedName;
                    AssetDatabase.RenameAsset(path, expectedName);
                })
                .SelectionObject = Value;
        }

        if (Value.audioMap == null)
        {
            return;
        }

        var audioPath = AssetDatabase.GetAssetPath(Value.audioMap);
        if (string.IsNullOrEmpty(audioPath))
        {
            return;
        }
        
        var expectedAudioName = expectedName + "_Audio";
        if (Value.audioMap.name != expectedAudioName)
        {
            result.AddWarning(
                    $"RecipePerformance's audio does not match its expected name: {Value.audioMap.name} -> should be {expectedAudioName}")
                .WithFix("Rename", () =>
                {
                    Value.audioMap.name = expectedAudioName;
                    AssetDatabase.RenameAsset(audioPath, expectedAudioName);
                })
                .SelectionObject = Value.audioMap;
        }
    }
}
#endif