using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0.Biomes;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    public struct X_BiomeDefinition : IDisposable
    {
        /// <summary>
        /// 
        /// </summary>
        private Color _debugColor;
        public Color DebugColor => _debugColor;

        /// <summary>
        /// 
        /// </summary>
        private BlobAssetReference<X_BlobCurve> _distanceToSeaCurve;
        public BlobAssetReference<X_BlobCurve> DistanceToSeaCurve => _distanceToSeaCurve;

        /// <summary>
        /// 
        /// </summary>
        private BlobAssetReference<X_BlobCurve> _distanceToBiomesCurve;
        public BlobAssetReference<X_BlobCurve> DistanceToBiomesCurve => _distanceToBiomesCurve;

        /// <summary>
        /// 
        /// </summary>
        private int _transitionLength;
        public int TransitionLength => _transitionLength;

        /// <summary>
        /// 
        /// </summary>
        private BlobAssetReference<X_BlobCurve> _noiseSeaMultiplierCurve;
        public BlobAssetReference<X_BlobCurve> NoiseSeaMultiplierCurve => _noiseSeaMultiplierCurve;

        private short _maxLakeDepth;
        public short MaxLakeDepth => _maxLakeDepth;

        private bool _terracing;
        public bool Terracing => _terracing;

        private X_NoiseDetails _lakeNoise;
        public X_NoiseDetails LakeNoise => _lakeNoise;

        private float _lakeNoiseThreshold;
        public float LakeNoiseThreshold => _lakeNoiseThreshold;

        private short _lakeDepthMultiplier;
        public short LakeDepthMultiplier => _lakeDepthMultiplier;

        private float _lakeDepthSmoothing;
        public float LakeDepthSmoothing => _lakeDepthSmoothing;

        private bool _lakeSeaBarriers;
        public bool LakeSeaBarriers => _lakeSeaBarriers;

        private X_RiverGenerationSettings _riverGenerationSettings;
        public X_RiverGenerationSettings RiverGenerationSettings => _riverGenerationSettings;

        private Vector2Int _noiseBasedElevationLayersMinMaxRange;
        public Vector2Int NoiseBasedElevationLayersMinMaxRange => _noiseBasedElevationLayersMinMaxRange;

        private int _noiseBasedElevationLayersCount;
        public int NoiseBasedElevationLayersCount => _noiseBasedElevationLayersCount;

        private int _noiseBasedElevationLayersStartIndex;
        public int NoiseBasedElevationLayersStartIndex => _noiseBasedElevationLayersStartIndex;

        public X_BiomeDefinition(BiomeDefinition biome, int noiseBasedElevationLayersStartIndex, int riverGenerationPathfindingCostsStartIndex)
        {
            _debugColor = biome.DebugColor;
            _distanceToSeaCurve = X_BlobCurve.Create(biome.DistanceToSeaCurve, Allocator.Persistent);
            _distanceToBiomesCurve = X_BlobCurve.Create(biome.DistanceToBiomesCurve, Allocator.Persistent);
            _transitionLength = biome.TransitionLength;
            _noiseSeaMultiplierCurve = X_BlobCurve.Create(biome.NoiseSeaMultiplier, Allocator.Persistent);
            _maxLakeDepth = biome.MaxLakeDepth;
            _terracing = biome.Terracing;
            _lakeNoise = new X_NoiseDetails(biome.LakeNoise);
            _lakeNoiseThreshold = biome.LakeNoiseThreshold;
            _lakeDepthMultiplier = biome.LakeDepthMultiplier;
            _lakeDepthSmoothing = biome.LakeDepthSmoothing;
            _lakeSeaBarriers = biome.LakeSeaBarriers;
            _noiseBasedElevationLayersMinMaxRange = biome.NoiseBasedElevationLayersMinMaxRange;
            _noiseBasedElevationLayersCount = biome.NoiseBasedElevationLayers.Length;
            _noiseBasedElevationLayersStartIndex = noiseBasedElevationLayersStartIndex;
            _riverGenerationSettings = biome.RiverGenerationSettings != null
                ? new X_RiverGenerationSettings(biome.RiverGenerationSettings, riverGenerationPathfindingCostsStartIndex)
                : X_RiverGenerationSettings.Null;
        }

        public void Dispose()
        {
            if (_distanceToBiomesCurve.IsCreated) _distanceToSeaCurve.Dispose();
            if (_distanceToBiomesCurve.IsCreated) _distanceToBiomesCurve.Dispose();
            if (_noiseSeaMultiplierCurve.IsCreated) _noiseSeaMultiplierCurve.Dispose();

            _riverGenerationSettings.Dispose();
        }
    }
}