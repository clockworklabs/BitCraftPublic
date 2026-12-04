using System;
using System.Collections.Generic;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Gradient;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Managed;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft._Project.Tools.WorldGenDOTS.Jobs;
using BitCraft._Project.Tools.WorldGenDOTS.System;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using BitCraft.WorldGeneration_4_0.Shapes;
using lisandroct.Core.Utils;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldPreview
    {
        public enum PlotType { Basic, ShapesOnly, BiomesNoise, ResourcesNoise, LakeAndRiverNoise }

        public event Action<Texture2D> OnNewTexture;

        private WorldDefinition WorldDefinition { get; }
        private int Step { get; set; }
        private int _displayedStep { get; set; }

        public Texture2D Texture { get; private set; }

        private static Color? _spawnColor;

        public static Color SpawnColor
        {
            get
            {
                if (!_spawnColor.HasValue)
                {
                    var r = EditorPrefs.GetFloat("WorldPreviewSpawnAreaR", 1);
                    var g = EditorPrefs.GetFloat("WorldPreviewSpawnAreaG", 0);
                    var b = EditorPrefs.GetFloat("WorldPreviewSpawnAreaB", 1);

                    _spawnColor = new Color(r, g, b);
                }

                return _spawnColor.Value;
            }
            set
            {
                _spawnColor = value;
                EditorPrefs.SetFloat("WorldPreviewSpawnAreaR", value.r);
                EditorPrefs.SetFloat("WorldPreviewSpawnAreaG", value.g);
                EditorPrefs.SetFloat("WorldPreviewSpawnAreaB", value.b);
            }
        }

        public static Gradient Gradient { get; } = new Gradient
        {
            mode = GradientMode.Blend,
            alphaKeys = new[] { new GradientAlphaKey(1, 0) },
            colorKeys = new[]
            {
                new GradientColorKey(Color.HSVToRGB(5 / 6f, 1, 1), 0),
                // new GradientColorKey(Color.HSVToRGB(5 / 6f, 1, 0.5f), 1 / 11f),
                // new GradientColorKey(Color.HSVToRGB(4 / 6f, 1, 0.5f), 2 / 11f),
                new GradientColorKey(Color.HSVToRGB(4 / 6f, 1, 1), 1 / 5f),
                new GradientColorKey(Color.HSVToRGB(3 / 6f, 1, 1), 2 / 5f),
                // new GradientColorKey(Color.HSVToRGB(3 / 6f, 1, 0.5f), 5 / 11f),
                // new GradientColorKey(Color.HSVToRGB(2 / 6f, 1, 0.5f), 6 / 11f),
                new GradientColorKey(Color.HSVToRGB(2 / 6f, 1, 1), 3 / 5f),
                new GradientColorKey(Color.HSVToRGB(1 / 6f, 1, 1), 4 / 5f),
                // new GradientColorKey(Color.HSVToRGB(1 / 6f, 1, 0.5f), 9 / 11f),
                // new GradientColorKey(Color.HSVToRGB(0, 1, 0.5f), 10 / 11f),
                new GradientColorKey(Color.HSVToRGB(0, 1, 1), 1)
            }
        };

        private Vector2Int Size { get; set; }

        private NativeArray<Color32> _textureData;

        private X_WorldGenInfo _worldGenInfo => X_WorldGeneration.SharedWorld;
        public static bool UseDOTS { get; set; } = true;
        private bool _displayedUseDots = UseDOTS;

        public WorldPreview(WorldDefinition worldDefinition, int step)
        {
            WorldDefinition = worldDefinition;
            Step = step;

            Update();
        }

        public void SetStep(int step)
        {
            Step = step;
        }

        public void Destroy()
        {
            Object.DestroyImmediate(Texture);
            if (_textureData.IsCreated)
            {
                _textureData.Dispose();
            }
        }

        private void CreateTexture(Vector2Int size)
        {
            if (Size == size &&
                _displayedStep == Step)
            {
                return;
            }
            if (_textureData.IsCreated)
            {
                _textureData.Dispose();
            }
            Object.DestroyImmediate(Texture);

            var worldSize = WorldDefinition.GetWorldSize(size);
            var width = Mathf.RoundToInt(worldSize.x / Step);
            var depth = Mathf.RoundToInt(worldSize.y / Step);
            Texture = new Texture2D(width, depth, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _textureData = Texture.GetRawTextureData<Color32>();

            Size = size;

            OnNewTexture?.Invoke(Texture);
        }

        public void Update() => Update(PlotType.Basic, true, false, false, false, 0f, -1);

        public unsafe void Update(PlotType plotType, bool showSpawn, bool debugStep, bool showBiomes, bool colorize,
            float waterAlpha, int extra, bool fullUpdate = false)
        {
            CreateTexture(WorldDefinition.Size);
            _displayedStep = Step;

            // var startTime = DateTime.UtcNow;
            var changedUseDots = _displayedUseDots != UseDOTS;
            _displayedUseDots = UseDOTS;
            if (UseDOTS)
            {
                var doUpdateWorldGenInfo = changedUseDots ||
                                           fullUpdate ||
                                           _worldGenInfo == null ||
                                           _worldGenInfo.WorldDefinition != WorldDefinition ||
                                           _worldGenInfo.Step != WorldDefinition.WorldMap.DebugStep;

                var jobStep = WorldDefinition.WorldMap.DebugStep;//* debugStep ? WorldDefinition.WorldMap.DebugStep : */WorldDefinition.Step;
                var biomeStep = WorldDefinition.Step * 6;

                if (!X_Noise.Initialized)
                {
                    X_Noise.Initialize();

                    //initialize simplex
                    new X_OpenSimplexJobs.InitializeOpenSimplexJob()
                    {
                        Gradients2D = X_Noise.Gradients2D,
                        All = X_Noise.All,
                        Lookup2D = X_Noise.Lookup2D,
                    }.Schedule().Complete();

                    //create noise helper simplex noise
                    new X_OpenSimplexJobs.CreateOpenSimplexJob()
                    {
                        SimplexNoise = X_Noise.NoiseHelperSimplexNoise,
                        Gradients2D = X_Noise.Gradients2D,
                        Seed = X_Noise.Seed,
                    }.Schedule().Complete();
                }

                if (doUpdateWorldGenInfo)
                {
                    X_WorldGeneration.UpdateSharedWorld(WorldDefinition);
                    _worldGenInfo.Initialize(jobStep, X_WorldGenInitializationCode.Shallow);

                    //create land shape simplexes
                    new X_OpenSimplexJobs.CreateOpenSimplexesJob()
                    {
                        SimplexNoise = _worldGenInfo.SimplexNoise,
                        Gradients2D = X_Noise.Gradients2D,
                        Seeds = _worldGenInfo.LandShapeSeeds,
                    }.Schedule(_worldGenInfo.LandShapesLength, 1).Complete();

                    var landShapeLength = _worldGenInfo.LandShapesLength;

                    //populate noise maps
                    new X_TerrainGraphJobs.GetLandShapeNoiseMapJob()
                    {
                        LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                        NoiseMaps = _worldGenInfo.NoiseMaps,
                        SimplexNoise = _worldGenInfo.SimplexNoise,
                        All = X_Noise.All,
                        Lookup2D = X_Noise.Lookup2D,
                        Step = jobStep,
                    }.Schedule(landShapeLength, 1).Complete();

                    //populate land shape terrain types
                    new X_ComputeTerrainTypeJobs.PopulateLandShapeMapsWithTerrainTypes()
                    {
                        LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                        NoiseMaps = _worldGenInfo.NoiseMaps,
                        LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                        LandShapeNoiseMaps = _worldGenInfo.LandShapeNoiseMaps,
                    }.Schedule(landShapeLength, 1).Complete();
                }

                new X_EditorToolJobs.UpdateWorldTextureJob()
                {
                    TextureData = _textureData,
                    TextureWidth = Texture.width,
                    TextureStep = Step,
                    Step = jobStep,
                    BiomeStep = biomeStep,
                    PlotType = (X_EditorToolJobs.PlotType)plotType,
                    Colorize = colorize,
                    Extra = extra,
                    UseDebugStep = debugStep,
                    ShowBiomes = showBiomes,
                    ShowSpawn = showSpawn,
                    WaterAlpha = waterAlpha,
                    Gradient = Gradient.DirectAccess(),
                    Biomes = _worldGenInfo.Biomes,
                    All = X_Noise.All,
                    OctaveOffsets = X_Noise.NoiseHelperOctaveOffsets,
                    SimplexNoise_NH = X_Noise.NoiseHelperSimplexNoise,
                    Lookup2D = X_Noise.Lookup2D,
                    SpawnColor = SpawnColor,
                    LandShapeAreaSum = _worldGenInfo.LandShapeAreaSum,
                    LandShapeNoiseMaps = _worldGenInfo.LandShapeNoiseMaps,
                    ResourceBiomes = _worldGenInfo.ResourceBiomes,
                    ResourceDefinitions = _worldGenInfo.ResourceDefinitions,
                    BiomeMapsValues = _worldGenInfo.BiomesMapValues,
                    IndexedResourceBiomes = _worldGenInfo.IndexedResourceBiomes,
                    NoiseBasedElevationLayers = _worldGenInfo.BiomeNoiseBasedElevationLayers,
                    LandShapeWaterMaps = _worldGenInfo.LandShapeWaterMaps,
                    LandShapeDefinitions = _worldGenInfo.LandShapeDefinitions,
                    DebugStep = WorldDefinition.WorldMap.DebugStep,
                    BiomeCount = _worldGenInfo.BiomesCount,
                }.Schedule(_textureData.Length, 1).Complete();
            }
            else
            {
                var textureWidth = Texture.width;
                var textureHeight = Texture.height;
                var worldMap = WorldDefinition.WorldMap;
                var biomesMap = WorldDefinition.BiomesMap;
                var entitiesMap = WorldDefinition.ResourcesMap;

                for (var y = 0; y < textureHeight; y++)
                {
                    for (var x = 0; x < textureWidth; x++)
                    {
                        var worldPosition = new Vector2(x, y) * Step;

                        _textureData[y * textureWidth + x] = GetColor(plotType, showSpawn, debugStep, showBiomes, colorize,
                            waterAlpha, extra, worldPosition, worldMap, biomesMap, entitiesMap);
                    }
                }
            }

            Texture.Apply();

            // var totalTime = DateTime.UtcNow.Subtract(startTime).TotalSeconds;
            // Debug.Log("Update Textures [" + (_useDOTS ? " DOTS" : "MG") + "]" + " completed after " + totalTime + " seconds.");
        }

        public void UpdateChunks(PlotType plotType, bool showSpawn, bool debugStep, bool showBiomes, bool colorize,
            float waterAlpha, int extra, HashSet<int> changedChunkIndices)
        {
            CreateTexture(WorldDefinition.Size);

            var textureWidth = Texture.width;
            var worldSize = WorldDefinition.GetWorldSize(WorldDefinition.Size);
            var chunkWidth = worldSize.x / Step / WorldDefinition.Size.x;
            var chunkHeight = worldSize.y / Step / WorldDefinition.Size.y;
            var worldMap = WorldDefinition.WorldMap;
            var biomesMap = WorldDefinition.BiomesMap;
            var entitiesMap = WorldDefinition.ResourcesMap;

            foreach (var changedChunkIndex in changedChunkIndices)
            {
                //Divide by 1000 because of how we calculate chunkIndex now
                var chunkX = changedChunkIndex % 1000;
                var chunkY = changedChunkIndex / 1000;
                var xStart = Mathf.RoundToInt(chunkX * chunkWidth);
                var xEnd = Mathf.RoundToInt(chunkX * chunkWidth + chunkWidth);
                var yStart = Mathf.RoundToInt(chunkY * chunkHeight);
                var yEnd = Mathf.RoundToInt(chunkY * chunkHeight + chunkHeight);

                for (var y = yStart; y < yEnd; y++)
                {
                    for (var x = xStart; x < xEnd; x++)
                    {
                        var worldPosition = new Vector2(x, y) * Step;

                        _textureData[y * textureWidth + x] = GetColor(plotType, showSpawn, debugStep, showBiomes,
                            colorize, waterAlpha, extra, worldPosition, worldMap, biomesMap, entitiesMap);
                    }
                }
            }

            Texture.Apply();
        }

        private Color GetColor(PlotType plotType, bool showSpawn, bool debugStep, bool showBiomes, bool colorize,
            float waterAlpha, int extra, Vector2 worldPosition, WorldMapDefinition worldMap,
            BiomesMapDefinition biomesMap, ResourcesMapDefinition entitiesMap)
        {
            var color = GetBaseColor(plotType, waterAlpha, extra, worldPosition, worldMap, biomesMap, entitiesMap);
            if (plotType == PlotType.LakeAndRiverNoise && color == Color.blue)
            {
                return color;
            }

            debugStep &= plotType != PlotType.Basic;

            if (debugStep && colorize)
            {
                var alpha = color.a;
                color = Gradient.Evaluate(color.r);
                color.a = alpha;
            }

            if (!debugStep || showBiomes)
            {
                var biomeColor = Color.white;

                if (biomesMap != null)
                {
                    var biome = biomesMap.GetAt(worldPosition);
                    if (biome != null)
                    {
                        biomeColor = biome.DebugColor;
                    }
                }

                color *= biomeColor;
            }

            if (showSpawn && biomesMap.IsSpawnAt(worldPosition))
            {
                color *= SpawnColor;
            }

            return color;
        }

        private Color GetBaseColor(PlotType plotType, float waterAlpha, int extra, Vector2 worldPosition,
            WorldMapDefinition worldMap, BiomesMapDefinition biomesMap, ResourcesMapDefinition entitiesMap)
        {
            var isWater = worldMap != null && worldMap.IsWater(worldPosition, true);
            var alpha = isWater ? waterAlpha : 1f;

            switch (plotType)
            {
                case PlotType.Basic:
                    {
                        var noise = isWater ? 1f : worldMap.GetNoise(worldPosition, true);

                        if (biomesMap != null)
                        {
                            noise = noise.Map(0, 1, 0.5f, 1);
                        }

                        return new Color(noise, noise, noise, alpha);
                    }
                case PlotType.ShapesOnly:
                    {
                        var noise = isWater ? 1f : worldMap.GetNoise(worldPosition, true);

                        return new Color(noise, noise, noise, alpha);
                    }
                case PlotType.BiomesNoise:
                    {
                        if (biomesMap == null || !(biomesMap.GetAt(worldPosition) is var biome && biome != null))
                        {
                            return new Color(1f, 1f, 1f, alpha);
                        }

                        var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                        var offsetCoordinates = coordinates.ToOffsetCoordinates();
                        var noise = biome.GetNormalizedNoise(offsetCoordinates.X, offsetCoordinates.Z);

                        return new Color(noise, noise, noise, alpha);
                    }
                case PlotType.ResourcesNoise:
                    {
                        if (biomesMap == null || entitiesMap == null ||
                            !(biomesMap.GetAt(worldPosition) is var biome && biome != null) ||
                            !(entitiesMap.GetResource(extra) is var entity && entity != null) ||
                            !(entity.GetBiome(biome) is var entityBiome && entityBiome != null))
                        {
                            return new Color(1f, 1f, 1f, alpha);
                        }

                        var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                        var offsetCoordinates = coordinates.ToOffsetCoordinates();
                        var noise = entityBiome.Get(offsetCoordinates.X, offsetCoordinates.Z);

                        var noiseThreshold = entityBiome.NoiseThreshold;
                        if (noise < noiseThreshold.x || noise > noiseThreshold.y)
                        {
                            noise = 0;
                        }

                        return new Color(noise, noise, noise, alpha);
                    }
                case PlotType.LakeAndRiverNoise:
                    {
                        if (biomesMap == null || !(biomesMap.GetAt(worldPosition) is var biome && biome != null))
                        {
                            return new Color(1f, 1f, 1f, alpha);
                        }

                        if (biome.LakeNoise.Seed == 0)
                        {
                            var biomeNoise = worldMap.GetNoise(worldPosition, true).Map(0, 1, 0.5f, 1);

                            return new Color(biomeNoise, biomeNoise, biomeNoise, alpha);
                        }

                        var coordinates = HexCoordinates.FromPosition(worldPosition.sX0Y(), 1, true);
                        var offsetCoordinates = coordinates.ToOffsetCoordinates();
                        var lakeNoise = 1f - biome.GetLakeNoise(offsetCoordinates.X, offsetCoordinates.Z);

                        return lakeNoise >= biome.LakeNoiseThreshold
                            ? new Color(0f, 0f, 1f, alpha)
                            : new Color(1f, 1f, 1f, alpha);
                    }
                default:
                    {
                        throw new UnityException("PlotType not supported");
                    }
            }
        }
    }
}