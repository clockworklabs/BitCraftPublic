using UnityEditor;

namespace BitCraft.Onboarding.New
{
    [InitializeOnLoad]
    public class QuestRegistryPopulator
    {
        private static QuestChainRegistry _registry;

        static QuestRegistryPopulator()
        {
            _registry = AssetDatabaseExtensions.DeepFindAssetOfType<QuestChainRegistry>("Assets/_Project/StaticAssets/ScriptableObjects");
            EditorApplication.projectChanged += OnProjectChanged;
        }

        private static void OnProjectChanged()
        {
            if (_registry == null)
            {
                return;
            }

            _registry.RefreshRegistryEditor();
            EditorUtility.SetDirty(_registry);
        }
    }
}