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
using BitCraft.StaticData;

[assembly:
    RegisterValidationRule(typeof(StaticDataIdValidator), Name = "Static Data Id Validator",
        Description =
            "Ensures that all Ids in the static data scriptable objects follow the correct convention and that there's no duplicate Ids amongst entries in the same table.")]

public class StaticDataIdValidator : GlobalValidator
{
    private const int ItemsToValidatePerFrame = 50;

    public override IEnumerable RunValidation(ValidationResult result)
    {
        var tableTypes = TypeCache.GetTypesDerivedFrom<StaticDataScriptableObject>()
            .Where(t => !t.IsAbstract && !t.IsInterface);

        int iteration = 0;
        foreach (var type in tableTypes)
        {
            var idIndex = new Dictionary<object, List<StaticDataScriptableObject>>();
            StaticDataCache.Refresh(type);
            yield return null;

            if (StaticDataCache.Get(type).First().IdIsAutoInc)
            {
                continue;
            }

            // Build dictionary first
            foreach (var obj in StaticDataCache.Get(type))
            {
                var ids = obj.GetAllSatsPrimaryKeys();
                foreach (var id in ids)
                {
                    if (!idIndex.ContainsKey(id))
                    {
                        idIndex.Add(id, new List<StaticDataScriptableObject>());
                    }
                    idIndex[id].Add(obj);
                    
                    iteration++;
                    if (iteration >= ItemsToValidatePerFrame)
                    {
                        iteration = 0;
                        yield return null;
                    }
                }
            }

            // Check for bad IDs
            foreach (var kvp in idIndex)
            {
                try
                {
                    var intKey = Convert.ToInt32(kvp.Key);
                    if (intKey < 0)
                    {
                        result.AddError(
                                $"The following {type.Name} entries have an id of {kvp.Key}, " +
                                $"and it should be positive: " +
                                $"{string.Join(", ", kvp.Value.Select(obj => obj.DisplayName))}")
                            .WithFix("Regenerate ID", () => { RegenerateIDs(kvp.Value); })
                            .SelectionObject = kvp.Value[0];
                    }
                }
                catch (Exception)
                {
                    // ignored
                }

                if (kvp.Value.Count > 1)
                {
                    result.AddError(
                        $"ID Collision on {type.Name}! More than one entry has an id of {kvp.Key}. " +
                        $"See the following entries: " +
                        $"{string.Join(", ", kvp.Value.Select(obj => obj.DisplayName))}")
                        .WithFix("Regenerate IDs", () => { RegenerateIDs(kvp.Value);})
                        .SelectionObject = kvp.Value[0];
                }
                
                iteration++;
                if (iteration >= ItemsToValidatePerFrame)
                {
                    iteration = 0;
                    yield return null;
                }
            }
        }
    }

    private void RegenerateIDs(List<StaticDataScriptableObject> badObjects)
    {
        foreach (var obj in badObjects)
        {
            var oldId = obj.id;
            var result = obj.GenerateIdIfBad();
            if (result.Successful)
            {
                obj.id = result.Id;
                EditorUtility.SetDirty(obj);
                Debug.Log($"Regenerated id of {obj.DisplayName}: {oldId} -> {result.Id}.");
            }
            else
            {
                Debug.LogError($"Couldn't regenerate ID of {obj.DisplayName}! Error message: {result}");
            }
            
            StaticDataCache.Refresh(obj.GetType());
        }
        Debug.Log($"Note that if regenerating IDs doesn't fix the issue, it's likely that the conflicting " +
                  $"objects are taking their IDs from the same source. For example, two Weapons that point to the same " +
                  $"Item will always have the same ID, and you'll have to manually change one of them to point to a new weapon.");
        
        AssetDatabase.SaveAssets();
    }
}
#endif