using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft.WorldGeneration_4_0.Biomes;
using Unity.Collections;
using Unity.Entities;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    public struct X_RiverGenerationSettings : IDisposable
    {
        public static X_RiverGenerationSettings Null = new X_RiverGenerationSettings() { _radius = -1 };
        public bool IsNull => _radius < 0;

        private int _radius;
        public int Radius => _radius;

        private BlobAssetReference<X_BlobCurve> _depthCurve;
        public BlobAssetReference<X_BlobCurve> DepthCurve => _depthCurve;

        private float _erosion;
        public float Erosion => _erosion;

        private int _minLakeCircumference;
        public int MinLakeCircumference => _minLakeCircumference;

        private int _pathfindingNodeLimit;
        public int PathfindingNodeLimit => _pathfindingNodeLimit;

        private int _pathfindingCostsStartIndex;
        public int PathfindingCostsStartIndex => _pathfindingCostsStartIndex;

        private int _pathfindingCostsLength;
        public int PathfindingCostsLength => _pathfindingCostsLength;

        public X_RiverGenerationSettings(RiverGenerationSettings riverGenerationSettings, int pathfindingCostsStartIndex)
        {
            _radius = riverGenerationSettings.Radius;
            _depthCurve = X_BlobCurve.Create(riverGenerationSettings.DepthCurve, Allocator.Persistent);
            _erosion = riverGenerationSettings.Erosion;
            _minLakeCircumference = riverGenerationSettings.MinLakeCircumference;
            _pathfindingNodeLimit = riverGenerationSettings.PathfindingNodeLimit;

            _pathfindingCostsLength = riverGenerationSettings.PathfindingCosts.Length;
            _pathfindingCostsStartIndex = pathfindingCostsStartIndex;
        }

        public void Dispose()
        {
            if (_depthCurve.IsCreated) _depthCurve.Dispose();
        }
    }
}