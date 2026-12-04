using UnityEditor;

namespace BitCraft.Multiplatform.TextMeshPro
{
    public static class SettingsRegister
    {
        [SettingsProvider]
        static SettingsProvider CreatePresetManagerProvider()
        {
            return AssetSettingsProvider.CreateProviderFromObject("Project/Multiplatform/TextMesh Pro", Settings.GetOrCreateSettings());
        }
    }
}