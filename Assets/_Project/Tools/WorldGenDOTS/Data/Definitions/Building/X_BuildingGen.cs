using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft._Project.Tools.WorldGenDOTS.Utilities;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building
{
    public struct X_BuildingGen
    {
        private int _buildingBiomeId;
        public int BuildingBiomeId => _buildingBiomeId;

        private Random _random;
        public Random Random => _random;

        private int _validOriginCountCurrent;
        public int ValidOriginCountCurrent => _validOriginCountCurrent;

        private int _validOriginCount;
        public int ValidOriginCount => _validOriginCount;

        private int _validOriginStartIndex;
        public int ValidOriginStartIndex => _validOriginStartIndex;

        private int _placementCount;
        public int PlacementCount => _placementCount;

        public X_BuildingGen(int buildingBiomeId, X_BuildingBiome buildingBiome)
        {
            _buildingBiomeId = buildingBiomeId;
            _random = X_MathUtils.CreateRandom(buildingBiome.PoissonDiscSampling.Seed);

            _validOriginCountCurrent = 0;
            _validOriginCount = 0;
            _placementCount = 0;
            _validOriginStartIndex = 0;
        }

        public void SetValidOriginCount(int validOriginCount)
        {
            _validOriginCount = validOriginCount;
        }

        public void SetValidOriginCountCurrent(int validOriginCount)
        {
            _validOriginCountCurrent = validOriginCount;
        }

        public void IncrementPlacementCount()
        {
            _placementCount++;
        }

        public void DecrementValidOriginCountCurrent()
        {
            _validOriginCountCurrent--;
        }

        public void SetRandom(Random rand)
        {
            _random = rand;
        }

        public void SetValidOriginStartIndex(int startIndex)
        {
            _validOriginStartIndex = startIndex;
        }
    }
}