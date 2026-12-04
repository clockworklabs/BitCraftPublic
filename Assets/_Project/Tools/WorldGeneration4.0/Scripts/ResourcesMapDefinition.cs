using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.WorldGeneration_4_0.Resources
{
    public class ResourcesMapDefinition : ScriptableObject
    {
        [SerializeField]
        private Seed _seed;
        public Seed Seed => _seed;

        [SerializeField]
        private ResourceDefinitionCollection _resourceCollection;
        public ResourceDefinition[] Resources => _resourceCollection.Resources;

        public int Count => Resources.Length;

        public ResourceDefinition GetResource(int index)
        {
            if (Resources == null || Resources.Length <= 0)
            {
                return null;
            }

            index = Mathf.Clamp(index, 0, Resources.Length - 1);

            return Resources[index];
        }
    }
}