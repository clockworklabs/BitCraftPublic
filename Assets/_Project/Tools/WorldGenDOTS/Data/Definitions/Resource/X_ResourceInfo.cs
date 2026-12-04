namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceInfo
    {
        private int _footprintStartIndex;
        public int FootprintStartIndex => _footprintStartIndex;

        private int _footprintCount;
        public int FootprintCount => _footprintCount;

        public X_ResourceInfo(int footprintStartIndex, int footprintCount)
        {
            _footprintStartIndex = footprintStartIndex;
            _footprintCount = footprintCount;
        }
    }
}