using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    [System.Serializable]
    public struct Seed
    {
        [SerializeField]
        private bool _fixed;
        public bool Fixed => _fixed;

        [SerializeField]
        private int _value;
        public int Value => _value;
    }
}