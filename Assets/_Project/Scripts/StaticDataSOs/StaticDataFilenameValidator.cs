#if UNITY_EDITOR && ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor.Validation;
using UnityEngine;
using UnityEditor;

[assembly:
    RegisterValidationRule(typeof(StaticDataFilenameValidator), Name = "Static Data Filename Validator",
        Description = "Creates a warning if there's a mismatch between a static data entry's display name and its filename.")]

public class StaticDataFilenameValidator : RootObjectValidator<StaticDataScriptableObject>
{
    [ValueDropdown("GetDerivedTypeNames")]
    public List<string> ignoredTypeNames;
    
    protected override void Validate(ValidationResult result)
    {
        ValidateFilename(result);
    }

    private void ValidateFilename(ValidationResult result)
    {
        if (ignoredTypeNames != null && ignoredTypeNames.Contains(Value.GetType().Name))
        {
            return;
        }
        
        var expectedName = Value.GenerateFileName();
        if (!Value.name.Contains(expectedName))
        {
            var path = AssetDatabase.GetAssetPath(Value);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var folderPath = Path.GetDirectoryName(path);
            var uniquePath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{expectedName}.asset");
            var correctedName = Path.GetFileNameWithoutExtension(uniquePath);

            result.AddWarning(
                    $"The {Value.GetType().Name} called '{Value.DisplayName}' doesn't match its filename of {Value.name}. " +
                    $"By convention, its filename should be {correctedName}")
                .WithFix($"Rename to {correctedName}", () => AssetDatabase.RenameAsset(path, correctedName));
        }
    }
    
    private IEnumerable<string> GetDerivedTypeNames()
    {
        return typeof(StaticDataScriptableObject)
            .Assembly
            .GetTypes()
            .Where(t => typeof(StaticDataScriptableObject).IsAssignableFrom(t) && !t.IsAbstract)
            .Select(t => t.Name);
    }
}
#endif