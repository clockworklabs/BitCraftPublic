using System;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Managed
{
    public class X_WorldGenRequest
    {
        private X_WorldGenInfo _worldGenInfo;
        public X_WorldGenInfo WorldGenInfo => _worldGenInfo;

        private X_WorldGenParameters _worldGenParameters;
        public X_WorldGenParameters WorldGenParameters => _worldGenParameters;

        private Action _preAction;
        public Action PreAction => _preAction;

        private Action _callback;
        public Action Callback => _callback;

        private bool _disposeGenInfoOnComplete;
        public bool DisposeGenInfoOnComplete => _disposeGenInfoOnComplete;

        private bool _immediate;
        public bool Immediate => _immediate;

        public X_WorldGenRequest(X_WorldGenInfo genInfo, X_WorldGenParameters worldGenParams, Action callback = null,
            Action preAction = null, bool disposeGenInfoOnComplete = false, bool immediate = false)
        {
            _worldGenInfo = genInfo;
            _worldGenParameters = worldGenParams;
            _callback = callback;
            _preAction = preAction;
            _disposeGenInfoOnComplete = disposeGenInfoOnComplete;
            _immediate = immediate;
        }
    }
}