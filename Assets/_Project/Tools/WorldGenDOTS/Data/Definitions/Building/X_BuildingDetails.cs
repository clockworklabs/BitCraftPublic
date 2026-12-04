using BitCraft.WorldGeneration_4_0.Buildings;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Building
{
    public struct X_BuildingDetails
    {
        private int _id;
        public int Id => _id;

        private int _footprintCount;
        public int FootprintCount => _footprintCount;

        private int _footprintStartIndex;
        public int FootprintStartIndex => _footprintStartIndex;

        private int _health;
        public int Health => _health;

        public X_BuildingDetails(BuildingDetails buildingDetails, int footprintStartIndex)
        {
            _id = buildingDetails.Id;
            _health = buildingDetails.Health;

            _footprintCount = buildingDetails.Footprint.Length;
            _footprintStartIndex = footprintStartIndex;
        }

    }
}