using BitCraft.WorldGeneration_4_0;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Noise
{
    public struct X_PoissonDiscSamplingDetails
    {
        private Seed _seed;
        public int Seed => _seed.Value;

        private int _minDistance;
        public int MinDistance => _minDistance;

        private int _attempts;
        public int Attempts => _attempts;

        public X_PoissonDiscSamplingDetails(PoissonDiscSamplingDetails samplingDetails)
        {
            _seed = samplingDetails._seed;
            _minDistance = samplingDetails.MinDistance;
            _attempts = samplingDetails.Attempts;
        }
    }
}