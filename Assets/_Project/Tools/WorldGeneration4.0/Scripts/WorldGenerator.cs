using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldGenerator : MonoBehaviour
    {
        [SerializeField]
        private WorldDefinition _definition;
        public WorldDefinition Definition => _definition;
    }
}