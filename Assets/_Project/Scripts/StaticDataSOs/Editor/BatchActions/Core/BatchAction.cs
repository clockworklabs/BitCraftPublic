#if ODIN_INSPECTOR
using System;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using UnityEditor;

namespace BitCraft.StaticData
{
    [Serializable]
    public abstract class BatchAction
    {
        protected abstract string Description { get; }
        protected abstract void Execute();

        [PureLabel, PropertyOrder(-1)]
        public string DescriptionLabel => Description;

        [Button("Execute")]
        public void ExecuteMain()
        {
            try
            {
                AssetDatabase.StartAssetEditing();
                Execute();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
        }
    }
}
#endif