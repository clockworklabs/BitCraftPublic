using BitCraft.WorldGeneration_4_0.Buildings;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building
{
    public struct X_BuildingDefinition
    {
        private int _id;
        public int Id => _id;

        private X_BuildingDetails _buildingDetails;
        public X_BuildingDetails BuildingDetails => _buildingDetails;

        private int _biomesCount;
        public int BiomesCount => _biomesCount;

        private int _biomeStartIndex;
        public int BiomeStartIndex => _biomeStartIndex;

        public X_BuildingDefinition(int id, BuildingDefinition buildingDefinition, int biomeStartIndex, int footprintStartIndex)
        {
            _id = id;
            _buildingDetails = new X_BuildingDetails(buildingDefinition.BuildingDetails, footprintStartIndex);
            _biomesCount = buildingDefinition.BiomesCount;
            _biomeStartIndex = biomeStartIndex;
        }
    }
}