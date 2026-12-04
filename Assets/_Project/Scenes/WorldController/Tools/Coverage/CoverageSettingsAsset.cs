using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// ScriptableObject asset for storing CoverageSettings.
    /// Create via Assets > Create > BitCraft > Coverage Settings.
    /// </summary>
    [CreateAssetMenu(fileName = "CoverageSettings", menuName = "BitCraft/Coverage Settings", order = 100)]
    public class CoverageSettingsAsset : ScriptableObject
    {
        [HideLabel]
        [InlineProperty]
        public CoverageSettings Settings = new();

        /// <summary>
        /// Get the settings from this asset.
        /// </summary>
        public CoverageSettings GetSettings() => Settings;

        /// <summary>
        /// Create a clone of the settings (for runtime use without modifying the asset).
        /// </summary>
        public CoverageSettings CloneSettings() => Settings.Clone();

#if UNITY_EDITOR
        [Button("Reset to Defaults", ButtonSizes.Medium)]
        [PropertyOrder(100)]
        private void ResetToDefaults()
        {
            Settings = new CoverageSettings();
            UnityEditor.EditorUtility.SetDirty(this);
        }

        [Button("Copy Settings JSON", ButtonSizes.Small)]
        [PropertyOrder(101)]
        private void CopyToClipboard()
        {
            var json = JsonUtility.ToJson(Settings, true);
            GUIUtility.systemCopyBuffer = json;
            Debug.Log("[CoverageSettingsAsset] Settings copied to clipboard as JSON.");
        }
#endif
    }
}