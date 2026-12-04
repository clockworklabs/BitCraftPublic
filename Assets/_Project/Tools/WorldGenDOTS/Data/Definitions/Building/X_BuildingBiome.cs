using BitCraft._Project.Tools.WorldGenDOTS.Data.Noise;
using BitCraft.WorldGeneration_4_0.Buildings;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building
{
    public struct X_BuildingBiome
    {
        private int _buildingIndex;
        public int BuildingIndex => _buildingIndex;

        private int _biomeIndex;
        public int BiomeIndex => _biomeIndex;

        private int _max;
        public int Max => _max;

        private X_PoissonDiscSamplingDetails _poissonDiscSampling;
        public X_PoissonDiscSamplingDetails PoissonDiscSampling => _poissonDiscSampling;

        public X_BuildingBiome(int buildingIndex, int biomeIndex, BuildingBiome buildingBiome)
        {
            _buildingIndex = buildingIndex;
            _biomeIndex = biomeIndex;
            _max = buildingBiome.Max;
            _poissonDiscSampling = new X_PoissonDiscSamplingDetails(buildingBiome.PoissonDiscSampling);
        }
    }
}