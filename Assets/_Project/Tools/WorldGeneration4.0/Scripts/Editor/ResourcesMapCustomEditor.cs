using UnityEditor;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    public class ResourcesMapCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty SeedProperty { get; set; }
        private SerializedProperty ResourceCollectionProperty { get; set; }

        private Editor _selectedEditor;
        private ResourcesDefinitionCollectionCustomEditor _resourcesDefinitionCollectionCustomEditor;

        public int SelectedIndex => _resourcesDefinitionCollectionCustomEditor == null ? -1 : _resourcesDefinitionCollectionCustomEditor.SelectedIndex;

        private void OnEnable()
        {
            SeedProperty = serializedObject.FindProperty("_seed");
            ResourceCollectionProperty = serializedObject.FindProperty("_resourceCollection");
        }

        private void OnDisable()
        {
            DestroyImmediate(_selectedEditor);
            _selectedEditor = null;
        }

        bool IStepEditor.OnInspectorGUI()
        {
            var dirtyGraph = false;

            serializedObject.Update();
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(SeedProperty);
            if (EditorGUI.EndChangeCheck())
            {
                dirtyGraph = true;
            }
            EditorGUILayout.PropertyField(ResourceCollectionProperty);
            serializedObject.ApplyModifiedProperties();

            CreateCachedEditor(ResourceCollectionProperty.objectReferenceValue, typeof(ResourcesDefinitionCollectionCustomEditor), ref _selectedEditor);

            if (_selectedEditor != null)
            {
                _resourcesDefinitionCollectionCustomEditor = _selectedEditor as ResourcesDefinitionCollectionCustomEditor;
                if (_resourcesDefinitionCollectionCustomEditor != null)
                {
                    return _resourcesDefinitionCollectionCustomEditor.OnInspectorGUIInternal(dirtyGraph);
                }
            }

            _resourcesDefinitionCollectionCustomEditor = null;

            return false;
        }

        bool IStepEditor.OnSceneGUI()
        {
            return false;
        }
    }
}