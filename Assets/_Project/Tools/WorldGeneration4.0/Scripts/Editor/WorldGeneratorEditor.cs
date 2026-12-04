using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.Tools;
using UnityEditor;

namespace BitCraft.WorldGeneration_4_0
{
    [CustomEditor(typeof(WorldGenerator))]
    public class WorldGeneratorEditor : Editor
    {
        private SerializedProperty DefinitionProperty { get; set; }
        private static Editor _definitionEditor;

        private void OnEnable()
        {
            DefinitionProperty = serializedObject.FindProperty("_definition");
        }

        private void OnDisable()
        {
            DestroyImmediate(_definitionEditor);
            _definitionEditor = null;
        }

        public override void OnInspectorGUI()
        {
            EditorApplication.QueuePlayerLoopUpdate();

            if (X_WorldGeneration.Instance.GeneratingWorld)
            {
                EditorGUILayout.LabelField("Generating World . . . ");
                return;
            }

            base.OnInspectorGUI();
            WorldPreview.UseDOTS = EditorGUILayout.Toggle("Render Preview with DOTS", WorldPreview.UseDOTS);

            CreateCachedEditor(DefinitionProperty.objectReferenceValue, typeof(WorldDefinitionCustomEditor), ref _definitionEditor);
            if (_definitionEditor is IStepEditor editor)
            {
                EditorGUILayout.Separator();
                editor.OnInspectorGUI();
            }
        }

        private void OnSceneGUI()
        {
            if (_definitionEditor is IStepEditor editor)
            {
                editor.OnSceneGUI();
            }
        }
    }
}