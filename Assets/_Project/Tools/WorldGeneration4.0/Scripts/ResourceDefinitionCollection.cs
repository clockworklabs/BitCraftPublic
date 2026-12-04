using UnityEngine;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    [CreateAssetMenu(fileName = "NewResourceCollection", menuName = "BitCraft/World Generation 4.0/Resource Collection")]
    public class ResourceDefinitionCollection : ScriptableObject
    {
        [SerializeField]
        private ResourceDefinition[] _resources;
        public ResourceDefinition[] Resources => _resources;
    }
}