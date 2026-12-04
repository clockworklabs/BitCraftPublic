#if UNITY_EDITOR
using TMPro;
using UnityEngine;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public static class StyleSheetManager
    {
        private static UnityEditor.SerializedObject _settingsObject;
        private static UnityEditor.SerializedObject SettingsObject => _settingsObject ?? (_settingsObject = new UnityEditor.SerializedObject(TMP_Settings.instance));

        private static UnityEditor.SerializedProperty _styleSheetProperty;
        private static UnityEditor.SerializedProperty StyleSheetProperty => _styleSheetProperty ?? (_styleSheetProperty = SettingsObject.FindProperty("m_defaultStyleSheet"));
    
        private static Object InitialStyleSheet { get; set; }
    
        public static void Setup(Platform platform)
        {
            InitialStyleSheet = StyleSheetProperty.objectReferenceValue;
        
            SettingsObject.Update();
            StyleSheetProperty.objectReferenceValue = Settings.GetStyleSheet(platform);
            SettingsObject.ApplyModifiedProperties();
        }

        public static void Clear()
        {
            SettingsObject.Update();
            StyleSheetProperty.objectReferenceValue = InitialStyleSheet;
            SettingsObject.ApplyModifiedProperties();
        }
    }
}
#endif