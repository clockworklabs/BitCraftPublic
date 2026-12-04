using BitCraft.Tools;
using UnityEditor;
using UnityEngine;

namespace BitCraft.HexTerrainTools
{
    public class HexTerrainDataCustomEditor : Editor
    {
        private int Step { get; set; }

        private UnityEditor.Tool _previousTool;
        private UnityEditor.Tool PreviousTool => _previousTool;
        private UnityEditor.Tool CurrentTool
        {
            get => UnityEditor.Tools.current;
            set
            {
                _previousTool = UnityEditor.Tools.current;
                UnityEditor.Tools.current = value;
            }
        }
        private bool Painting
        {
            get => CurrentTool == UnityEditor.Tool.None;
            set
            {
                if (value == Painting)
                {
                    return;
                }

                CurrentTool = value ? UnityEditor.Tool.None : PreviousTool;
            }
        }

        private HexTerrainData Data => target as HexTerrainData;

        private SerializedProperty TerrainElevationProperty { get; set; }
        private SerializedProperty WaterElevationProperty { get; set; }
        private SerializedProperty LayersMapProperty { get; set; }
        private SerializedProperty EntitiesDataProperty { get; set; }

        private Editor _terrainElevationEditor;
        private Editor _waterElevationEditor;
        private Editor _layersEditor;
        private Editor _entitiesEditor;

        private void OnEnable()
        {
            TerrainElevationProperty = serializedObject.FindProperty("_heightMap");
            WaterElevationProperty = serializedObject.FindProperty("_waterHeightMap");
            LayersMapProperty = serializedObject.FindProperty("_layersMap");
            EntitiesDataProperty = serializedObject.FindProperty("_entityData");

            Undo.undoRedoPerformed += UndoRedoPerformed;
        }

        private void OnDisable()
        {
            DestroyImmediate(_terrainElevationEditor);
            DestroyImmediate(_waterElevationEditor);
            DestroyImmediate(_layersEditor);
            DestroyImmediate(_entitiesEditor);

            Painting = false;

            Undo.undoRedoPerformed -= UndoRedoPerformed;
        }

        public override void OnInspectorGUI()
        {
            var step = Step;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Toggle(step == 1, "Terrain Elevation", GUI.skin.button))
            {
                step = 1;
            }
            else if (step == 1)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 2, "Water Elevation", GUI.skin.button))
            {
                step = 2;
            }
            else if (step == 2)
            {
                step = 0;
            }
            if (GUILayout.Toggle(step == 3, "Layers", GUI.skin.button))
            {
                step = 3;
            }
            else if (step == 3)
            {
                step = 0;
            }

            if (GUILayout.Toggle(step == 4, "Entities", GUI.skin.button))
            {
                step = 4;
            }
            else if (step == 4)
            {
                step = 0;
            }
            EditorGUILayout.EndHorizontal();

            Painting = step > 0;

            if (Step != step)
            {
                switch (Step)
                {
                    case 1:
                        DestroyImmediate(_terrainElevationEditor);
                        break;
                    case 2:
                        DestroyImmediate(_waterElevationEditor);
                        break;
                    case 3:
                        DestroyImmediate(_layersEditor);
                        break;
                    case 4:
                        DestroyImmediate(_entitiesEditor);
                        break;
                }
            }

            EditorGUILayout.Separator();

            switch (step)
            {
                case 1:
                    CreateCachedEditor(target, typeof(TerrainElevationEditor), ref _terrainElevationEditor);
                    if (_terrainElevationEditor is StepEditor terrainEditor)
                    {
                        EditorGUILayout.Separator();
                        terrainEditor.OnInspectorGUI();
                    }

                    break;
                case 2:
                    CreateCachedEditor(target, typeof(WaterElevationEditor), ref _waterElevationEditor);
                    if (_waterElevationEditor is StepEditor waterEditor)
                    {
                        EditorGUILayout.Separator();
                        waterEditor.OnInspectorGUI();
                    }

                    break;
                case 3:
                    CreateCachedEditor(target, typeof(LayersEditor), ref _layersEditor);
                    if (_layersEditor is StepEditor layersEditor)
                    {
                        EditorGUILayout.Separator();
                        if (layersEditor.OnInspectorGUI())
                        {
                            Data.ReportLayersDataChange();
                        }
                    }

                    break;
                case 4:
                    CreateCachedEditor(target, typeof(EntitiesEditor), ref _entitiesEditor);
                    if (_entitiesEditor is StepEditor entitiesEditor)
                    {
                        EditorGUILayout.Separator();
                        if (entitiesEditor.OnInspectorGUI())
                        {
                            Data.ReportEntitiesChange();
                        }
                    }

                    break;
            }

            Step = step;
        }

        public void OnSceneGUI(Vector3 worldPosition)
        {
            switch (Step)
            {
                case 1:
                    if (_terrainElevationEditor is StepEditor terrainEditor)
                    {
                        Undo.RecordObject(TerrainElevationProperty.objectReferenceValue, "Paint elevation");
                        if (terrainEditor.OnSceneGUI(worldPosition))
                        {
                            Data.ReportElevationChange();
                        }
                    }
                    break;
                case 2:
                    if (_waterElevationEditor is StepEditor waterEditor)
                    {
                        Undo.RecordObject(WaterElevationProperty.objectReferenceValue, "Paint water elevation");
                        if (waterEditor.OnSceneGUI(worldPosition))
                        {
                            Data.ReportElevationChange();
                        }
                    }
                    break;
                case 3:
                    if (_layersEditor is StepEditor layersEditor)
                    {
                        Undo.RecordObject(LayersMapProperty.objectReferenceValue, "Paint layers");
                        layersEditor.OnSceneGUI(worldPosition);
                    }
                    break;
                case 4:
                    if (_entitiesEditor is StepEditor entitiesEditor)
                    {
                        Undo.RecordObject(EntitiesDataProperty.objectReferenceValue, "Paint entities");
                        if (entitiesEditor.OnSceneGUI(worldPosition))
                        {
                            Data.ReportEntitiesChange();
                        }
                    }
                    break;
            }
        }

        private void UndoRedoPerformed()
        {
            Data.ReportEntitiesChange();
        }
    }
}