using BitCraft.WorldGeneration_4_0.Resources;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceDefinition
    {
        private int _id;
        public int Id => _id;

        private X_ResourceDetails _resourceDetails;
        public X_ResourceDetails ResourceDetails => _resourceDetails;

        private int _biomeStartIndex;
        public int BiomeStartIndex => _biomeStartIndex;

        private int _biomeCount;
        public int BiomeCount => _biomeCount;

        public X_ResourceDefinition(int id, ResourceDefinition resourceDefinition, int biomeStartIndex, int biomeCount)
        {
            _id = id;
            _resourceDetails =
                new X_ResourceDetails(resourceDefinition.ResourceDetails);
            _biomeStartIndex = biomeStartIndex;
            _biomeCount = biomeCount;
        }
    }
}