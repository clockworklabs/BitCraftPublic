using System.Text;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.WorldGeneration_4_0.Biomes;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    public class ResourcesDefinitionCollectionCustomEditor : Editor
    {
        private SerializedProperty ResourcesProperty { get; set; }
        private ListInspectorEditor ResourcesInspector { get; set; }

        private WorldDefinition WorldDefinition { get; set; }
        private BiomesMapDefinition BiomesMap { get; set; }

        private Editor _selectedEditor;

        public int SelectedIndex => ResourcesInspector.SelectedIndex;

        private bool DirtyGraph { get; set; }
        private int LastDebugIndex { get; set; }

        private StringBuilder DebugBuilder { get; } = new StringBuilder();

        private X_WorldGenInfo _worldGenInfo => X_WorldGeneration.SharedWorld;

        private void OnEnable()
        {
            ResourcesProperty = serializedObject.FindProperty("_resources");
            ResourcesInspector = new ListInspectorEditor(ResourcesProperty);

            var path = AssetDatabase.GetAssetPath(target);
            WorldDefinition = AssetDatabase.LoadAssetAtPath<WorldDefinition>(path);
            BiomesMap = AssetDatabase.LoadAssetAtPath<BiomesMapDefinition>(path);

            DirtyGraph = true;
            LastDebugIndex = -1;
        }

        private void OnDisable()
        {
            DestroyImmediate(_selectedEditor);
            _selectedEditor = null;
        }

        public bool OnInspectorGUIInternal(bool dirtyGraph)
        {
            serializedObject.Update();
            serializedObject.ApplyModifiedProperties();

            DirtyGraph = dirtyGraph;
            var dirty = false;

            var previous = SelectedIndex;
            var selected = ResourcesInspector.SelectedIndex;
            if (!dirtyGraph && ResourcesInspector.OnInspectorGUI())
            {
                DirtyGraph = previous == SelectedIndex;
                dirty = true;
            }
            if (ResourcesInspector.SelectedIndex >= 0)
            {
                if (ResourcesInspector.SelectedIndex != selected || dirty)
                {
                    CreateCachedEditor(ResourcesInspector.Selected.objectReferenceValue, null, ref _selectedEditor);
                    if (_selectedEditor is ResourcesDefinitionEditor definitionEditor)
                    {
                        definitionEditor.SetFilter(BiomesMap);
                    }
                }

                if (_selectedEditor != null)
                {
                    EditorGUI.BeginChangeCheck();
                    _selectedEditor.OnInspectorGUI();
                    if (EditorGUI.EndChangeCheck())
                    {
                        if (SelectedIndex >= LastDebugIndex)
                        {
                            LastDebugIndex = SelectedIndex - 1;
                        }
                        dirty = true;
                    }

                    EditorGUILayout.Space();

                    if (GUILayout.Button("Debug Step"))
                    {
                        var resourceDefinition = ResourcesInspector.Selected.objectReferenceValue as ResourceDefinition;
                        if (resourceDefinition != null)
                        {
                            var resourceClumpId = resourceDefinition.ResourceDetails?.ClumpId ?? -1;
                            if (resourceClumpId >= 0)
                            {
                                if (DirtyGraph)
                                {
                                    LastDebugIndex = -1;
                                    DirtyGraph = false;
                                }

                                if (WorldDefinition != null &&
                                    _worldGenInfo == null)
                                {
                                    X_WorldGeneration.UpdateSharedWorld(WorldDefinition);

                                    var genParams = X_WorldGenerator.DefaultWorldGenParameters;
                                    genParams.SetDebugIndexStart(LastDebugIndex + 1);
                                    genParams.SetDebugIndexEnd(SelectedIndex + 1);
                                    genParams.SetFilterCode(X_WorldGenFilterCode.All);
                                    X_WorldGeneration.Instance.GenerateWorld(_worldGenInfo, genParams, () =>
                                    {
                                        GenerateCallback(resourceDefinition, resourceClumpId);
                                    });
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                DestroyImmediate(_selectedEditor);
                _selectedEditor = null;
            }

            return dirty;
        }

        private void GenerateCallback(ResourceDefinition resourceDefinition, int resourceClumpId)
        {
            LastDebugIndex = SelectedIndex;

            var biomes = BiomesMap.Count;
            var totalHexCount = 0f;
            var count = 0;
            var biomesTotal = new float[biomes];
            var biomesCount = new int[biomes];
            for (int i = 0, n = _worldGenInfo.EntityWidthDepth; i < n; i++)
            {
                var node = _worldGenInfo.EntityNodes[i];
                if (node.AnyUnderwater(_worldGenInfo.TerrainNodes) ||
                    node.HasBuilding)
                {
                    continue;
                }

                totalHexCount++;

                var resource = false;
                if (node.HasResource &&
                    _worldGenInfo.ResourceDatas.TryGetValue(node.ResourceDataId, out var resourceData) &&
                    resourceData.IsCenter)
                {
                    resource = _worldGenInfo.ResourceDefinitions[resourceData.ResourceIndex].ResourceDetails.ClumpId ==
                               resourceClumpId;
                }

                if (resource)
                {
                    count++;
                }

                for (var j = 0; j < biomes; j++)
                {
                    var biomeValue = node.GetBiomeValue(j, _worldGenInfo.BiomesMultipliers, _worldGenInfo.BiomesCount);
                    if (biomeValue <= 0)
                    {
                        continue;
                    }

                    biomesTotal[j] += biomeValue;
                    if (resource)
                    {
                        biomesCount[j]++;
                    }
                }
            }

            DebugBuilder.Clear();
            DebugBuilder.AppendLine(resourceDefinition.name);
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
                DebugBuilder.AppendLine($"{BiomesMap.GetBiome(i).name} - {t} of small hex ≈ {t / 9216} of chunks");
                DebugBuilder.AppendLine($"Total in biome: {c} ≈ {d * 9216} per chunk");
            }

            Debug.Log(DebugBuilder);
        }
    }
}