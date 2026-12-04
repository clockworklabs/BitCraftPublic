using UnityEditor;
using UnityEngine;

namespace BitCraft.IconsTool
{
    [CustomEditor(typeof(Generator))]
    public class GeneratorEditor : Editor
    {
        public void ForceUpdateEditor()
        {
            EditorUtility.SetDirty(target);
        }

        private SerializedProperty CameraProperty { get; set; }
        private SerializedProperty waitForAllSpriteValidationsBeforeReport { get; set; }
        private SerializedProperty useIgnoreListForValidationIfSceneObjectsAreUsed { get; set; }
        private SerializedProperty useIgnoreListForCsvPaths { get; set; }
        private SerializedProperty ignoredSceneObjects { get; set; }
        private SerializedProperty ignoredSpritePathsFromCsv { get; set; }

        private Editor _layerEditor;

        private void OnEnable()
        {
            CameraProperty = serializedObject.FindProperty("_camera");
            waitForAllSpriteValidationsBeforeReport = serializedObject.FindProperty("waitForAllSpriteValidationsBeforeReport");
            useIgnoreListForValidationIfSceneObjectsAreUsed = serializedObject.FindProperty("useIgnoreListForValidationIfSceneObjectsAreUsed");
            useIgnoreListForCsvPaths = serializedObject.FindProperty("useIgnoreListForCsvPaths");
            ignoredSceneObjects = serializedObject.FindProperty("ignoredSceneObjects");
            ignoredSpritePathsFromCsv = serializedObject.FindProperty("ignoredSpritePathsFromCsv");
        }

        private void OnDisable()
        {
            DestroyImmediate(_layerEditor);
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            EditorGUILayout.PropertyField(CameraProperty);

            GUILayout.Label("Report Configs");
            EditorGUILayout.PropertyField(waitForAllSpriteValidationsBeforeReport);

            GUILayout.Label("Use IgnoreList");
            EditorGUILayout.PropertyField(useIgnoreListForValidationIfSceneObjectsAreUsed);
            EditorGUILayout.PropertyField(useIgnoreListForCsvPaths, new GUIContent("Use Ignore List For Static Data Paths"));
            EditorGUILayout.PropertyField(ignoredSceneObjects);
            EditorGUILayout.PropertyField(ignoredSpritePathsFromCsv, new GUIContent("Ignored Sprite Paths From Static Data"));
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();

            CreateCachedEditor(target, typeof(LayerEditor), ref _layerEditor);
            _layerEditor.OnInspectorGUI();

            EditorGUILayout.Space();

            // Main Inspector Buttons
            if (GUILayout.Button("Validate Scene Objects Are Used In Static Data"))
            {
                ((Generator)target).ValidateSceneObjectsAreUsedInStaticData();
            }

            if (GUILayout.Button("Validate Sprite Paths In Static Data"))
            {
                // send finish updating .. would be opposite
                ((Generator)target).ValidateSpritePathsInStaticData(ForceUpdateEditor);
            }

            if (GUILayout.Button("Add Unused Scene Objects to Ignore List"))
            {
                ((Generator)target).AddUnusedSceneObjectsToIgnoreList();
            }

            if (GUILayout.Button("Add Invalid Sprite Paths to Ignore List"))
            {
                ((Generator)target).AddInvalidSpritePathsToIgnoreList();
            }

            // Main Inspector Buttons
            // HIDE RENDER ALL
            //if (GUILayout.Button("Render ALL"))
            //{
            //    ((Generator)target).Render();
            //}

            if (!EditorApplication.isPlaying)
            {
                if (_layerEditor is LayerEditor layerEditor && layerEditor.SelectedObject != null)
                {
                    // Main Inspector Buttons
                    if (GUILayout.Button("Render Selected Only"))
                    {
                        RenderFilter filter;
                        switch (layerEditor.SelectedObject)
                        {
                            case Layer layer:
                                {
                                    filter = new RenderFilter(layer);
                                    break;
                                }
                            case Icon icon:
                                {
                                    filter = new RenderFilter(icon);
                                    break;
                                }
                            default:
                                return;
                        }
                        ((Generator)target).Render(filter);
                    }
                }
            }
        }
    }
}