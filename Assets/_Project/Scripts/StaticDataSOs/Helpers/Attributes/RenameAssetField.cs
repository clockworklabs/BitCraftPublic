using System;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using System.IO;
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.StaticData
{
    /// <summary>
    /// Put this on a string field only.
    /// If this field gets renamed, a popup will come up asking the user if they also want to rename the scriptable
    /// object itself.
    /// </summary>
    [IncludeMyAttributes]
    [DelayedProperty, OnValueChanged("@BitCraft.StaticData.RenameAssetField.OnNameChanged($property, $value)")]
    public class RenameAssetField : Attribute
    {
#if UNITY_EDITOR && ODIN_INSPECTOR
        public static void OnNameChanged(InspectorProperty prop, string value)
        {
            var obj = prop.SerializationRoot.ValueEntry.WeakSmartValue as StaticDataScriptableObject;
            if (obj == null)
            {
                return;
            }
            
            var path = AssetDatabase.GetAssetPath(obj);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var newFileName = obj.GenerateFileName();
            if (newFileName.Equals(obj.name))
            {
                return;
            }
            
            var folderPath = Path.GetDirectoryName(path);
            var uniquePath = AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{newFileName}.asset");
            newFileName = Path.GetFileNameWithoutExtension(uniquePath);

            var ok = EditorUtility.DisplayDialog("Rename",
                $"You're about to rename this row to {value}, but the ScriptableObject's name is " +
                $"still {obj.name}. Also rename the ScriptableObject to {newFileName}?", "Yes", "No");

            if (!ok)
            {
                return;
            }

            AssetDatabase.RenameAsset(path, newFileName);
        }
#endif
    }
}