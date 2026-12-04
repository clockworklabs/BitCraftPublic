using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEditor;

namespace BitCraft.WorldGeneration_4_0.Buildings
{
    public class BuildingsMapCustomEditor : Editor, IStepEditor
    {
        private SerializedProperty SeedProperty { get; set; }
        private SerializedProperty BuildingCollectionProperty { get; set; }

        private WorldDefinition WorldDefinition { get; set; }
        private BiomesMapDefinition BiomesMap { get; set; }

        private Editor _selectedEditor;
        private BuildingDefinitionCollectionCustomEditor _buildingDefinitionCollectionCustomEditor;

        public int SelectedIndex => _buildingDefinitionCollectionCustomEditor == null ? -1 : _buildingDefinitionCollectionCustomEditor.SelectedIndex;

        private void OnEnable()
        {
            SeedProperty = serializedObject.FindProperty("_seed");
            BuildingCollectionProperty = serializedObject.FindProperty("_buildingCollection");

            var path = AssetDatabase.GetAssetPath(target);
            BiomesMap = AssetDatabase.LoadAssetAtPath<BiomesMapDefinition>(path);

            WorldDefinition = AssetDatabase.LoadAssetAtPath<WorldDefinition>(path);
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
            EditorGUILayout.PropertyField(BuildingCollectionProperty);
            serializedObject.ApplyModifiedProperties();

            CreateCachedEditor(BuildingCollectionProperty.objectReferenceValue, typeof(BuildingDefinitionCollectionCustomEditor), ref _selectedEditor);

            if (_selectedEditor != null)
            {
                _buildingDefinitionCollectionCustomEditor = _selectedEditor as BuildingDefinitionCollectionCustomEditor;
                if (_buildingDefinitionCollectionCustomEditor != null)
                {
                    return _buildingDefinitionCollectionCustomEditor.OnInspectorGUIInternal(WorldDefinition, BiomesMap);
                }
            }

            _buildingDefinitionCollectionCustomEditor = null;

            return false;
        }

        bool IStepEditor.OnSceneGUI()
        {
            if (_selectedEditor != null)
            {
                _buildingDefinitionCollectionCustomEditor = _selectedEditor as BuildingDefinitionCollectionCustomEditor;
                if (_buildingDefinitionCollectionCustomEditor != null)
                {
                    return _buildingDefinitionCollectionCustomEditor.OnSceneGUIInternal();
                }
            }

            return false;
        }
    }
}