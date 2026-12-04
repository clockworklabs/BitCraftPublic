using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.StaticData
{
    public class IdGenerationProcessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets,
            string[] movedAssets,
            string[] movedFromAssetPaths)
        {
            foreach (var path in importedAssets)
            {
                if (!path.StartsWith(StaticDataHelper.StaticDataSOPath))
                {
                    continue;
                }
                
                var obj = AssetDatabase.LoadAssetAtPath<StaticDataScriptableObject>(path);
                if (obj != null)
                {
                    CheckId(obj);
                }
            }
        }

        private static void CheckId(StaticDataScriptableObject obj)
        {
            var result = obj.GenerateIdIfBad();
            if (result.Successful && obj.id != result.Id)
            {
                obj.id = result.Id;
                EditorUtility.SetDirty(obj);
            }

            if (!result.Successful)
            {
                EditorUtility.DisplayDialog("Static Data Error",
                    $"An error occurred when postprocessing the static data scriptable object: {AssetDatabase.GetAssetPath(obj)}\n\n" +
                    $"{result.ErrorMessage}\n\nIt's likely that it has a bad Id now, and may have to be deleted.",
                    "Ok");
            }
        }
    }
}