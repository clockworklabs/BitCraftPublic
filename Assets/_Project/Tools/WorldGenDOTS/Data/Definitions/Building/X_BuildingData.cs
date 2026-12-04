using BitCraft.Spacetime;
using BitCraft.WorldGeneration_4_0;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building
{
    public struct X_BuildingData
    {
        public bool IsCenter => _buildingDefId >= 0;

        private int _buildingDefId;
        public int BuildingDefId => _buildingDefId;

        private HexDirection _direction;
        public HexDirection Direction => _direction;

        private bool _ignored;
        public bool Ignored => _ignored;

        private int _buildingBiomeId;
        public int BuildingBiomeId => _buildingBiomeId;

        public X_BuildingData(WorldGraph.BuildingData buildingData, int buildingBiomeId)
        {
            _buildingDefId = buildingData.Details.Id;
            _direction = buildingData.Direction;
            _ignored = buildingData.Ignored;
            _buildingBiomeId = buildingBiomeId;
        }

        public X_BuildingData(int buildingDefId, HexDirection direction, bool ignored, int buildingBiomeId)
        {
            _buildingDefId = buildingDefId;
            _direction = direction;
            _ignored = ignored;
            _buildingBiomeId = buildingBiomeId;
        }

        public void SetBuildingId(int buildingDefId)
        {
            _buildingDefId = buildingDefId;
        }

        public void SetDirection(HexDirection direction)
        {
            _direction = direction;
        }

        public void SetIgnored(bool ignored)
        {
            _ignored = ignored;
        }

        public void SetBiome(int biome)
        {
            _buildingBiomeId = biome;
        }
    }
}