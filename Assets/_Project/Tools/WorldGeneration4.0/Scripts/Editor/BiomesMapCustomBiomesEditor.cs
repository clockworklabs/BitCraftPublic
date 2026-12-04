using System.Collections.Generic;
using System.IO;
using System.Linq;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft._Project.Tools.WorldGenDOTS.WorldEditing;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static BitCraft.WorldGeneration_4_0.WorldPreview;

namespace BitCraft.WorldGeneration_4_0.Biomes
{
    public class BiomesMapCustomBiomesEditor : BiomesMapCustomEditor, IStepEditor
    {
        private enum NoiseDebugOption { Biome, LakeAndRiver }

        private NoiseDebugOption? _selectedNoiseDebugOption;
        private NoiseDebugOption SelectedNoiseDebugOption
        {
            get
            {
                _selectedNoiseDebugOption ??= (NoiseDebugOption)EditorPrefs.GetInt("BiomeDefinitionNoiseDebugOption", 0);

                return _selectedNoiseDebugOption.Value;
            }
            set
            {
                _selectedNoiseDebugOption = value;
                EditorPrefs.SetInt("BiomeDefinitionNoiseDebugOption", (int)value);
            }
        }

        private ListInspectorEditor _biomesInspector;
        private Editor _selectedEditor;
        private Vector3[][] _riverPreviewPoints;

        private X_WorldGenInfo _worldGenInfo => X_WorldGeneration.SharedWorld;
        private bool _dirty;

        private void OnEnable()
        {
            var biomesProperty = serializedObject.FindProperty("_biomes");
            _biomesInspector = new ListInspectorEditor(biomesProperty);
        }

        private void OnDisable()
        {
            DestroyImmediate(_selectedEditor);
            _selectedEditor = null;

            Painting = false;
        }

        bool IStepEditor.OnInspectorGUI()
        {
            //use _dirty for asynchronous dirty setting.
            var dirty = _dirty;
            if (_dirty)
            {
                _dirty = false;
            }

            EditorGUI.BeginDisabledGroup(_biomesInspector.SelectedIndex <= 0);
            if (GUILayout.Button("Fill"))
            {
                Undo.RecordObject(target, "Fill with selected biome");
                Definition.FillWithBiome(_biomesInspector.SelectedIndex);
                if (UseDOTS)
                {
                    X_BiomeEditorHelper.FillWithBiome(_biomesInspector.SelectedIndex);
                }
                dirty = true;
            }
            EditorGUI.EndDisabledGroup();

            if (GUILayout.Button("Export Map as PNG"))
            {
                ExportMapAsPng();
            }

            if (GUILayout.Button("Import Biome Image"))
            {
                ImportBiomeImage();
                dirty = true;
            }

            if (GUILayout.Toggle(Painting, $"{(Painting ? "Stop" : "Start")} Painting", GUI.skin.button))
            {
                if (!Painting)
                {
                    Painting = true;
                }
            }
            else if (Painting)
            {
                Painting = false;
            }

            if (Painting)
            {
                BrushSize = EditorGUILayout.Slider("Brush Size", BrushSize, 2, 8000);
            }

            EditorGUI.BeginChangeCheck();
            serializedObject.Update();
            serializedObject.ApplyModifiedProperties();
            if (_biomesInspector.OnInspectorGUI())
            {
                dirty = true;
            }

            if (_biomesInspector.SelectedIndex >= 0)
            {
                var biome = _biomesInspector.Selected.objectReferenceValue as BiomeDefinition;
                CreateCachedEditor(biome, null, ref _selectedEditor);
                if (_selectedEditor != null)
                {
                    _selectedEditor.OnInspectorGUI();
                }
            }
            else
            {
                DestroyImmediate(_selectedEditor);
                _selectedEditor = null;
            }

            EditorGUILayout.Space();

            SelectedNoiseDebugOption = (NoiseDebugOption)EditorGUILayout.EnumPopup("Debug Noise", SelectedNoiseDebugOption);
            if (EditorGUI.EndChangeCheck())
            {
                dirty = true;
            }

            if (SelectedNoiseDebugOption == NoiseDebugOption.LakeAndRiver && GUILayout.Button("Preview Rivers"))
            {
                X_WorldGeneration.UpdateSharedWorld(WorldDefinition);
                var genParams = X_WorldGenerator.DefaultWorldGenParameters;
                genParams.SetFilterCode(X_WorldGenFilterCode.AllExceptResources);
                X_WorldGeneration.Instance.GenerateWorld(_worldGenInfo, genParams,
                    () =>
                    {
                        //reset the preview points
                        _riverPreviewPoints = new Vector3[_worldGenInfo.Rivers.Count()][];

                        //get all river points and put them into the preview points array
                        var rivers = _worldGenInfo.Rivers.GetValueArray(Allocator.Temp);
                        for (int i = 0; i < rivers.Length; i++)
                        {
                            var river = rivers[i];

                            //get all river path points
                            var riverPoints = new Vector3[river.RiverPathLength];
                            for (int j = 0; j < river.RiverPathLength; j++)
                            {
                                var riverPathNodeIndex = river.RiverPathStartIndex + j;
                                var nodeIndex = _worldGenInfo.RiverPaths[riverPathNodeIndex];
                                var terrainNode = _worldGenInfo.TerrainNodes[nodeIndex];
                                riverPoints[j] = terrainNode.Coordinates.ToCenterPosition(true);
                            }

                            //update the preview river array
                            _riverPreviewPoints[i] = riverPoints;
                        }

                        //dispose native collections
                        rivers.Dispose();

                        _dirty = true;
                    });
            }


            if (dirty && UseDOTS)
            {
                //update biome
                X_WorldGeneration.SharedWorld.RefreshBiomes(false);
            }

            return dirty;
        }

        bool IStepEditor.OnSceneGUI()
        {
            if (SelectedNoiseDebugOption == NoiseDebugOption.LakeAndRiver && _riverPreviewPoints != null)
            {
                Handles.color = Color.blue;
                Handles.zTest = CompareFunction.LessEqual;

                foreach (var points in _riverPreviewPoints)
                {
                    Handles.DrawAAPolyLine(14f, points);
                }
            }

            if (!Painting)
            {
                return false;
            }

            return OnSceneGUIInternal();
        }

        protected override string PaintActionName => "Paint biomes map";

        protected override void Paint(Vector3 worldPosition)
        {
            Definition.Paint(_biomesInspector.SelectedIndex, worldPosition, BrushSize);
            if (UseDOTS)
            {
                X_BiomeEditorHelper.PaintBiome(_biomesInspector.SelectedIndex, worldPosition, BrushSize);
            }
        }

        public PlotType GetPlotType()
        {
            switch (SelectedNoiseDebugOption)
            {
                case NoiseDebugOption.LakeAndRiver:
                    return PlotType.LakeAndRiverNoise;
                default:
                    return PlotType.BiomesNoise;
            }
        }

        private void ExportMapAsPng()
        {
            if (WorldDefinition == null || WorldDefinition.WorldMap == null)
            {
                Debug.LogError("World Definition or World Map is not set up.");
                return;
            }

            var path = EditorUtility.SaveFilePanel("Export Map as PNG", "", "WorldMap", "png");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var biomeStep = WorldDefinition.Step * 6;
            var worldSize = WorldDefinition.GetWorldSize(WorldDefinition.Size);
            var width = Mathf.RoundToInt(worldSize.x / biomeStep);
            var height = Mathf.RoundToInt(worldSize.y / biomeStep);
            var worldMap = WorldDefinition.WorldMap;
            var biomes = Definition.Biomes;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var worldPosition = new Vector2(x * biomeStep, y * biomeStep);
                    var isWater = worldMap.IsWater(worldPosition);

                    Color color;
                    if (isWater)
                    {
                        // Use the biome's color with lower opacity for water
                        var biome = Definition.GetAt(worldPosition);
                        color = biome != null ? new Color(biome.DebugColor.r, biome.DebugColor.g, biome.DebugColor.b, 0.5f) : new Color(1f, 1f, 1f, 0.5f);
                    }
                    else
                    {
                        // Use the currently painted biome's color
                        var biome = Definition.GetAt(worldPosition);
                        color = biome != null ? biome.DebugColor : Color.white;
                    }

                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            var bytes = texture.EncodeToPNG();
            DestroyImmediate(texture);

            File.WriteAllBytes(path, bytes);

            // Log biome color legend
            if (biomes != null)
            {
                var legend = "Biome Color Legend:\n";
                for (var i = 0; i < biomes.Length; i++)
                {
                    var biome = biomes[i];
                    if (biome != null)
                    {
                        legend += $"  [{i}] {biome.name}: #{ColorUtility.ToHtmlStringRGB(biome.DebugColor)}\n";
                    }
                }
                Debug.Log(legend);
            }

            Debug.Log($"Map exported to: {path} ({width}x{height} pixels)");
        }

        private void ImportBiomeImage()
        {
            var path = EditorUtility.OpenFilePanel("Import Biome Image", "", "png");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var biomes = Definition.Biomes;
            if (biomes == null || biomes.Length == 0)
            {
                Debug.LogError("No biomes defined. Add biomes to the biomes map before importing.");
                return;
            }

            var bytes = File.ReadAllBytes(path);
            var texture = new Texture2D(2, 2);
            texture.LoadImage(bytes);

            var width = texture.width;
            var height = texture.height;

            Undo.RecordObject(target, "Import biome image");

            // Pre-allocate the values array for the image dimensions
            var maxCoord = Mathf.Max(width, height) - 1;
            var requiredCapacity = maxCoord * maxCoord + 2 * maxCoord + 3;
            Definition.EnsureCapacity(requiredCapacity);

            // Build biome color lookup
            var biomeColors = new Color[biomes.Length];
            for (var i = 0; i < biomes.Length; i++)
            {
                biomeColors[i] = biomes[i] != null ? biomes[i].DebugColor : Color.black;
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var pixelColor = texture.GetPixel(x, y);

                    // Find the closest biome by color distance
                    var closestBiome = 0;
                    var closestDistance = float.MaxValue;

                    for (var i = 0; i < biomeColors.Length; i++)
                    {
                        var dist = ColorDistanceSqr(pixelColor, biomeColors[i]);
                        if (dist < closestDistance)
                        {
                            closestDistance = dist;
                            closestBiome = i;
                        }
                    }

                    Definition.SetBiomeAtPixel(x, y, closestBiome);
                }
            }

            DestroyImmediate(texture);
            EditorUtility.SetDirty(target);

            Debug.Log($"Biome image imported from: {path} ({width}x{height} pixels)");
        }

        private static float ColorDistanceSqr(Color a, Color b)
        {
            var dr = a.r - b.r;
            var dg = a.g - b.g;
            var db = a.b - b.b;
            return dr * dr + dg * dg + db * db;
        }
    }
}