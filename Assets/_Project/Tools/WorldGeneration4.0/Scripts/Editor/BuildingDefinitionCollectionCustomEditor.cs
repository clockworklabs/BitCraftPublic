using System;
using System.Text;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.WorldGeneration_4_0.Biomes;
using lisandroct.Core.Utils;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Buildings
{
    public class BuildingDefinitionCollectionCustomEditor : Editor
    {
        private SerializedProperty BuildingsProperty { get; set; }
        private ListInspectorEditor BuildingsInspector { get; set; }

        private BuildingsMapDefinition Definition => target as BuildingsMapDefinition;

        private X_WorldGenInfo _worldGenInfo => X_WorldGeneration.SharedWorld;

        private Editor _selectedEditor;

        public int SelectedIndex => BuildingsInspector.SelectedIndex;
        public SerializedObject SelectedSerializedObject { get; set; }
        private bool SelectedOnly { get; set; }

        private bool Preview { get; set; }
        private StringBuilder DebugBuilder { get; } = new StringBuilder();

        private void OnEnable()
        {
            BuildingsProperty = serializedObject.FindProperty("_buildings");
            BuildingsInspector = new ListInspectorEditor(BuildingsProperty);

            Undo.undoRedoPerformed += UndoRedoPerformed;
        }

        private void OnDisable()
        {
            DestroyImmediate(_selectedEditor);
            _selectedEditor = null;

            Undo.undoRedoPerformed -= UndoRedoPerformed;
        }

        public bool OnInspectorGUIInternal(WorldDefinition worldDefinition, BiomesMapDefinition biomesMap)
        {
            var dirty = false;

            serializedObject.Update();

            EditorGUI.BeginChangeCheck();
            if (EditorGUI.EndChangeCheck())
            {
                dirty = true;
            }

            serializedObject.ApplyModifiedProperties();

            var selected = BuildingsInspector.SelectedIndex;
            if (BuildingsInspector.OnInspectorGUI())
            {
                dirty = true;
            }
            if (BuildingsInspector.SelectedIndex >= 0)
            {
                var reference = BuildingsInspector.Selected.objectReferenceValue;
                if (BuildingsInspector.SelectedIndex != selected)
                {
                    SelectedSerializedObject = new SerializedObject(reference);
                    if (SelectedOnly)
                    {
                        GenerateWorld(RepaintSceneView);
                    }
                }

                if (BuildingsInspector.SelectedIndex != selected || dirty)
                {
                    CreateCachedEditor(reference, null, ref _selectedEditor);
                    if (_selectedEditor is BuildingDefinitionEditor definitionEditor)
                    {
                        definitionEditor.SetFilter(biomesMap);
                    }
                }

                if (_selectedEditor != null)
                {
                    EditorGUI.BeginChangeCheck();
                    _selectedEditor.OnInspectorGUI();
                    if (EditorGUI.EndChangeCheck())
                    {
                        dirty = true;
                    }
                }
            }
            else
            {
                DestroyImmediate(_selectedEditor);
                _selectedEditor = null;
            }

            if (SelectedIndex >= 0)
            {
                if (GUILayout.Button("Debug Step"))
                {
                    Preview = false;
                    GenerateWorld(() => DebugStepCallback(worldDefinition, biomesMap));
                }

                EditorGUILayout.Space();
                EditorGUILayout.Space();
            }

            GUI.enabled = SelectedIndex >= 0;
            EditorGUI.BeginChangeCheck();
            SelectedOnly = GUILayout.Toggle(SelectedOnly, "Selected Only");
            if (EditorGUI.EndChangeCheck() && BuildingsProperty.arraySize > 1)
            {
                GenerateWorld(RepaintSceneView);
            }
            GUI.enabled = true;
            if (GUILayout.Button("Preview"))
            {
                Preview = true;
                GenerateWorld(RepaintSceneView);
            }

            return dirty;
        }

        public void DebugStepCallback(WorldDefinition worldDefinition, BiomesMapDefinition biomesMap)
        {
            var worldGenInfo = _worldGenInfo;
            var buildingDefinition = worldDefinition.BuildingsMap.GetBuilding(SelectedIndex);
            var buildingId = buildingDefinition.BuildingDetails.Id;

            var biomes = biomesMap.Count;
            var totalHexCount = 0f;
            var count = 0;
            var biomesTotal = new float[biomes];
            var biomesCount = new int[biomes];
            for (int i = 0, n = worldGenInfo.EntityWidthDepth; i < n; i++)
            {
                var node = worldGenInfo.EntityNodes[i];
                if (node.AnyUnderwater(worldGenInfo.TerrainNodes))
                {
                    continue;
                }

                totalHexCount++;

                var building = false;
                if (node.HasBuilding &&
                    worldGenInfo.BuildingDatas.TryGetValue(node.BuildingDataId, out var buildingData) &&
                    buildingData.IsCenter)
                {
                    building = worldGenInfo.Buildings[buildingData.BuildingDefId].BuildingDetails.Id ==
                               buildingId;
                }

                if (building)
                {
                    count++;
                }

                for (var j = 0; j < biomes; j++)
                {
                    var biomeValue = node.GetBiomeValue(j, worldGenInfo.BiomesMultipliers,
                        worldGenInfo.BiomesCount);
                    if (biomeValue <= 0)
                    {
                        continue;
                    }

                    biomesTotal[j] += biomeValue;
                    if (building)
                    {
                        biomesCount[j]++;
                    }
                }
            }

            DebugBuilder.Clear();
            DebugBuilder.AppendLine(buildingDefinition.name);
            DebugBuilder.AppendLine(
                $"World Area: {totalHexCount} of small hex in world ≈ {totalHexCount / 9216} of chunks");
            var density = count / totalHexCount;
            DebugBuilder.AppendLine($"Total Count: {count} ≈ {density * 9216} per chunk");
            DebugBuilder.AppendLine();
            DebugBuilder.AppendLine("--------------------------------------------------------");
            for (var i = 0; i < biomes; i++)
            {
                var t = biomesTotal[i];
                var c = biomesCount[i];
                if (t <= 0 || c <= 0)
                {
                    continue;
                }

                var d = c / t;

                DebugBuilder.AppendLine();
                DebugBuilder.AppendLine(
                    $"{biomesMap.GetBiome(i).name} - {t} of small hex ≈ {t / 9216} of chunks");
                DebugBuilder.AppendLine($"Total in biome: {c} ≈ {d * 9216} per chunk");
            }

            Debug.Log(DebugBuilder);

            RepaintSceneView();
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="callback"></param>
        private void GenerateWorld(Action callback)
        {
            var genParams = X_WorldGenerator.DefaultWorldGenParameters;
            genParams.SetFilterCode(X_WorldGenFilterCode.BuildingsOnly);
            genParams.SetDebugIndexEnd(SelectedOnly ? SelectedIndex : -1);
            X_WorldGeneration.Instance.GenerateWorld(_worldGenInfo, genParams, callback);
        }

        public bool OnSceneGUIInternal()
        {
            if (!Preview)
            {
                return false;
            }

            var dirty = false;

            var id = SelectedOnly && SelectedSerializedObject != null
                ? SelectedSerializedObject.FindProperty("_buildingDetails").FindPropertyRelative("_id").intValue
                : -1;

            var worldGenInfo = _worldGenInfo;
            if (!worldGenInfo.Locked)
            {
                for (int i = 0, n = worldGenInfo.EntityWidthDepth; i < n; i++)
                {
                    var node = worldGenInfo.EntityNodes[i];

                    var hasBuilding = false;
                    X_BuildingData buildingData = new X_BuildingData();
                    if (node.HasBuilding &&
                        worldGenInfo.BuildingDatas.TryGetValue(node.BuildingDataId, out buildingData) &&
                        buildingData.IsCenter)
                    {
                        hasBuilding = worldGenInfo.Buildings[buildingData.BuildingDefId].BuildingDetails.Id ==
                                      id;
                    }

                    if (!hasBuilding)
                    {
                        continue;
                    }

                    var position = node.GetWorldPosition(worldGenInfo.TerrainNodes).sX0Z();

                    Handles.color = buildingData.Ignored ? Color.red : Color.white;

                    var entranceDelta = buildingData.Direction.Forward() * 20;
                    ExtraHandles.DrawCircle(position + entranceDelta, 5);

                    if (SelectedOnly)
                    {
                        if (Handles.Button(position, Quaternion.LookRotation(Vector3.up), 20, 20,
                                Handles.CircleHandleCap))
                        {
                            // serializedObject.Update();
                            Undo.RecordObject(target, "Update ignored buildings");
                            Definition.ToggleIgnored(i, SelectedIndex);
                            EditorUtility.SetDirty(target);
                            // serializedObject.ApplyModifiedPropertiesWithoutUndo();
                            buildingData.SetIgnored(Definition.IsIgnored(i, SelectedIndex));
                            worldGenInfo.BuildingDatas[i] = buildingData;

                            dirty = true;
                        }
                    }
                    else
                    {
                        ExtraHandles.DrawCircle(position, 20);
                    }

                    Handles.color = Color.white;
                }
            }

            return dirty;
        }

        private void UndoRedoPerformed()
        {
            GenerateWorld(RepaintSceneView);
        }

        private static void RepaintSceneView() => SceneView.RepaintAll();
    }
}