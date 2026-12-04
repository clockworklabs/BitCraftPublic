using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class GlobalParams : MonoBehaviour
    {
        [Serializable]
        private struct DebugItem
        {
            [ReadOnly]
            [TableColumnWidth(160, resizable: false)]
            public string ParamName;

            public ParamProvider Provider;
        }

        [SerializeField]
        private GlobalParamProviders providers;

        [ShowInInspector]
        [HideInEditorMode]
        [TableList(AlwaysExpanded = true, HideToolbar = true)]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Shows in inspector")]
        private List<DebugItem> GlobalParamsDebugView
        {
            get { if (globalParamsDebugView == null) globalParamsDebugView = CreateDebugView(); return globalParamsDebugView; }
            set { globalParamsDebugView = value; }
        }
        private List<DebugItem> globalParamsDebugView;

        private List<ParamProvider> instantiatedProviders;

        public static GlobalParams Instance;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            instantiatedProviders = new List<ParamProvider>();
            providers.CloneParamProviders(instantiatedProviders);
            instantiatedProviders.RemoveAll(a => a == null);

            foreach (ParamProvider paramProvider in instantiatedProviders)
                paramProvider.Initialize(transform, 0);
        }

        public void UpdateManual()
        {
            foreach (ParamProvider paramProvider in instantiatedProviders)
            {
                paramProvider.Update();

                if (paramProvider.IsDirty)
                {
                    if (paramProvider.ParamType == AudioParam.Type.Float)
                        Audio.SetGlobalParam(paramProvider.ParamName, paramProvider.FloatParam);

                    if (paramProvider.ParamType == AudioParam.Type.String)
                        Audio.SetGlobalParam(paramProvider.ParamName, paramProvider.StringParam);

                    paramProvider.IsDirty = false;
                }
            }
        }

        private List<DebugItem> CreateDebugView()
        {
            if (instantiatedProviders == null)
                return null;

            var view = new List<DebugItem>(instantiatedProviders
                .Where(provider => provider != null)
                .Select(provider => new DebugItem() { ParamName = provider.ParamName, Provider = provider })
                );

            return view;
        }
    }
}