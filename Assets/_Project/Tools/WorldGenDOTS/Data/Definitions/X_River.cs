using BitCraft.WorldGeneration_4_0;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Definitions
{
    /// <summary>
    /// DOTS translation for <see cref="WorldGraph.River"/>
    /// </summary>
    public struct X_River
    {
        /// <summary>
        /// note: id is useful for when we sort and filter rivers
        /// note: this is a local id (rivers are created per lake)
        /// </summary>
        private int _localId;
        public int LocalId => _localId;

        private int _sourceLakeId;
        public int SourceLakeId => _sourceLakeId;

        private int _targetLakeId;
        public int TargetLakeId => _targetLakeId;

        private int _sourceNodeId;
        public int SourceNodeId => _sourceNodeId;

        private int _targetNodeId;
        public int TargetNodeId => _targetNodeId;

        private int _length;
        public int Length => _length;

        private int _riverPathStartIndex;
        public int RiverPathStartIndex => _riverPathStartIndex;

        private int _riverPathLength;
        public int RiverPathLength => _riverPathLength;

        private int _pathNodeLimit;
        public int PathNodeLimit => _pathNodeLimit;

        public int2 LakeRiverId => new int2(_sourceLakeId, _localId);

        public X_River(int localId, int sourceLakeId, int targetLakeId, int length)
        {
            _localId = localId;

            _sourceLakeId = sourceLakeId;
            _targetLakeId = targetLakeId;
            _length = length;

            _sourceNodeId = default;
            _targetNodeId = default;

            _riverPathLength = 0;
            _riverPathStartIndex = -1;
            _pathNodeLimit = 0;
        }

        public void SetSourceNode(int sourceLakeNodeId)
        {
            _sourceNodeId = sourceLakeNodeId;
        }

        public void SetTargetNode(int targetLakeNodeId)
        {
            _targetNodeId = targetLakeNodeId;
        }

        public void SetLength(int distance)
        {
            _length = distance;
        }

        public void SetRiverPathLength(int length)
        {
            _riverPathLength = length;
        }

        public void SetRiverPathStartIndex(int index)
        {
            _riverPathStartIndex = index;
        }

        public void SetPathNodeLimit(int pathNodeLimit)
        {
            _pathNodeLimit = pathNodeLimit;
        }
    }
}