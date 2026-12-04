using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    [System.Serializable]
    public class PoissonDiscSamplingDetails
    {
        [SerializeField]
        public Seed _seed;
        public int Seed => _seed.Value;

        [SerializeField]
        private int _minDistance = 100;
        public int MinDistance => _minDistance;

        [SerializeField]
        private int _attempts = 40;
        public int Attempts => _attempts;
    }
}