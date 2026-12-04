using FMODUnity;
using Sirenix.OdinInspector;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace BitCraft.Audio.Params
{
    public class GlobalParamProviders : ScriptableObject
    {
        [InlineButton("Refresh", "", Icon = SdfIconType.ArrowClockwise)]
        [ListDrawerSettings(ListElementLabelName = "ParamName")]
        public List<AudioParam> Params = new();

        public void CloneParamProviders(List<ParamProvider> paramProviders)
        {
            paramProviders.AddRange(Params.Select(x => x?.Provider?.Clone()));
        }

#if UNITY_EDITOR
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void Refresh()
        {
            EditorUtils.LoadPreviewBanks();

            EditorUtils.System.getParameterDescriptionList(out var allFmodParams);
            foreach(var fmodParam in allFmodParams)
            {
                if (!fmodParam.flags.HasFlag(FMOD.Studio.PARAMETER_FLAGS.GLOBAL))
                    continue;

                bool alreadyExists = Params.Any(x => x.ParamName.Equals(fmodParam.name));
                if (alreadyExists)
                    continue;

                Params.Add(new AudioParam(fmodParam));
            }

            for(int i = Params.Count - 1; i >= 0; i--)
            {
                var param = Params[i];

                bool belongsInList = allFmodParams.Any(x => param.ParamName.Equals(x.name));
                if (belongsInList)
                    continue;

                Params.RemoveAt(i);
            }

            EditorUtils.UnloadPreviewBanks();

            EditorUtility.SetDirty(this);
        }
#endif
    }
}