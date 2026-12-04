using BitCraft.Spacetime;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions.Resource
{
    public struct X_ResourceData
    {
        public bool IsCenter => _resourceIndex >= 0;

        private int _resourceIndex;
        public int ResourceIndex => _resourceIndex;

        private int _resourceId;
        public int ResourceId => _resourceId;

        private HexDirection _direction;
        public HexDirection Direction => _direction;

        private bool _hasDirection;
        public bool HasDirection => _hasDirection;

        public X_ResourceData(int resourceIndex, HexDirection hexDirection, bool hasDirection, int resourceId)
        {
            _resourceIndex = resourceIndex;
            _resourceId = resourceId;
            _direction = hexDirection;
            _hasDirection = hasDirection;
        }

    }
}