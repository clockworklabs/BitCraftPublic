#if UNITY_EDITOR
using System;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public class Settings : ScriptableObject
    {
        private const string Path = "Assets/_Project/Settings/TMPSetupSettings.asset";

        [SerializeField]
        private StyleSheetTarget[] _styleSheets;
        private StyleSheetTarget[] StyleSheets => _styleSheets;

        public static Settings GetOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<Settings>(Path);
            if (settings == null)
            {
                settings = CreateInstance<Settings>();

                AssetDatabase.CreateAsset(settings, Path);
                AssetDatabase.SaveAssets();
            }

            return settings;
        }

        public static TMP_StyleSheet GetStyleSheet(Platform platform)
        {
            var settings = GetOrCreateSettings();
            foreach (var styleSheet in settings.StyleSheets)
            {
                if ((styleSheet.target & platform) > 0)
                {
                    return styleSheet.styleSheet;
                }
            }

            return null;
        }
    }    
    
    [Serializable]
    public struct StyleSheetTarget
    {
        [PlatformTarget]
        public int target;
        public TMP_StyleSheet styleSheet;
    }
}
#endif