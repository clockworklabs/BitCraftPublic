using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0.Shapes;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    public struct X_LandShapeDefinition
    {
        private RectInt _bounds;
        public RectInt Bounds => _bounds;

        private X_NoiseDetails _noise;
        public X_NoiseDetails Noise => _noise;

        private float _landThreshold;
        public float LandThreshold => _landThreshold;

        private int _areaStartIndex;
        public int AreaStartIndex => _areaStartIndex;

        private readonly int _widthStep;
        public int WidthStep => _widthStep;

        private readonly int _heightStep;
        public int HeightStep => _heightStep;

        private int _areaStep;
        public int AreaStep => _areaStep;

        public X_LandShapeDefinition(int areaStartIndex, LandShapeDefinition landShapeDef, int step)
        {
            _areaStartIndex = areaStartIndex;
            _bounds = landShapeDef.Bounds;
            _noise = new X_NoiseDetails(landShapeDef.Noise);
            _landThreshold = landShapeDef.LandThreshold;
            _widthStep = landShapeDef.Bounds.width / step; // (int)math.round((float)landShapeDef.Bounds.width / step);
            _heightStep = landShapeDef.Bounds.height / step; //(int)math.round((float)landShapeDef.Bounds.height / step);
            _areaStep = _widthStep * _heightStep;
        }
    }
}