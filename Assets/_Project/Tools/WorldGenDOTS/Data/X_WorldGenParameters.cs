using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data
{
    public struct X_WorldGenParameters
    {
        private readonly int _parallelForBatchSize;
        public int ParallelForBatchSize => _parallelForBatchSize;

        private readonly int _worldDefinitionStep;
        public int WorldDefinitionStep => _worldDefinitionStep;

        private X_WorldGenFilterCode _filterCode;
        public X_WorldGenFilterCode FilterCode => _filterCode;

        private int _debugIndexStart;
        public int DebugIndexStart => _debugIndexStart;

        private int _debugIndexEnd;
        public int DebugIndexEnd => _debugIndexEnd;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="step"></param>
        /// <param name="parallelForBatchSize"></param>
        /// <param name="filter"></param>
        public X_WorldGenParameters(int step, int parallelForBatchSize, X_WorldGenFilterCode filter = X_WorldGenFilterCode.All)
        {
            _worldDefinitionStep = step;
            _parallelForBatchSize = parallelForBatchSize;
            _filterCode = filter;
            _debugIndexEnd = -1;
            _debugIndexStart = -1;
        }

        public void SetFilterCode(X_WorldGenFilterCode filterCode)
        {
            _filterCode = filterCode;
        }

        public void SetDebugIndexStart(int index)
        {
            _debugIndexStart = index;
        }

        public void SetDebugIndexEnd(int index)
        {
            _debugIndexEnd = index;
        }
    }
}