namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceClump
    {
        private int _resourceIdStartIndex;
        public int ResourceIdStartIndex => _resourceIdStartIndex;

        private int _resourceIdCount;
        public int ResourceIdCount => _resourceIdCount;

        private int _footprintStartIndex;
        public int FootprintStartIndex => _footprintStartIndex;

        private int _footprintCount;
        public int FootprintCount => _footprintCount;

        public X_ResourceClump(int resourceIdStartIndex, int resourceIdCount, int footprintStartIndex, int footprintCount)
        {
            _resourceIdStartIndex = resourceIdStartIndex;
            _resourceIdCount = resourceIdCount;

            _footprintStartIndex = footprintStartIndex;
            _footprintCount = footprintCount;
        }
    }
}