using System;
using BitCraft._Project.Tools.WorldGenDOTS.Data.AnimationCurve;
using BitCraft.WorldGeneration_4_0.Peaks;
using Unity.Entities;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    public struct X_Mountain : IDisposable
    {
        private Vector2 _center;
        public Vector2 Center => _center;

        private float _radius;
        public float Radius => _radius;

        private float _sqrRadius;
        public float SqrRadius => _sqrRadius;

        private int _height;
        public int Height => _height;

        private Vector2 _peakOffset;
        public Vector2 PeakOffset => _peakOffset;

        private BlobAssetReference<X_BlobCurve> _shapeCurve;
        public BlobAssetReference<X_BlobCurve> ShapeCurve => _shapeCurve;

        private Vector2 _peakPosition;
        public Vector2 PeakPosition => _peakPosition;

        public X_Mountain(Mountain mountain)
        {
            _center = mountain.center;
            _radius = mountain.radius;
            _height = mountain.height;
            _peakOffset = mountain.peakOffset;
            _shapeCurve = X_BlobCurve.Create(mountain.shape);
            _sqrRadius = _radius * _radius;

            _peakPosition = _center + _peakOffset;
        }

        public void Dispose()
        {
            if (_shapeCurve.IsCreated) _shapeCurve.Dispose();
        }
    }
}