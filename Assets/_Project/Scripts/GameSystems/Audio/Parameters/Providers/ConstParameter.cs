using System.Collections.Generic;
using FMOD;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using FMODUnity;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio.Params
{
    public class ConstParameter : ParamProvider
    {
        public override string OutputDescription => "Outputs a constant number or string as a parameter.";
        protected override float DefaultTickInterval => 0;

        [SerializeField, ShowIf("@this.ParamType", AudioParam.Type.Float)]
        private float outputFloat;

        [SerializeField, ShowIf("@this.ParamType", AudioParam.Type.String)]
        [ValueDropdown("GetPossibleStringOutputs")]
        private string outputString;

        protected override ParamProvider CreateClone()
        {
            return new ConstParameter { outputFloat = outputFloat, outputString = outputString };
        }

        protected override void Start()
        {
            if (ParamType == AudioParam.Type.Float)
            {
                SetParam(outputFloat);
            }

            if (ParamType == AudioParam.Type.String)
            {
                SetParam(outputString);
            }
        }

        protected override void Update(float dt) { }

#if UNITY_EDITOR && ODIN_INSPECTOR
        private IEnumerable<string> GetPossibleStringOutputs(InspectorProperty prop)
        {
            EditorUtils.LoadPreviewBanks();
            
            var audioRef = (AudioReference)(prop.FindParent(p => p.ValueEntry.WeakSmartValue is AudioReference, false).ValueEntry.WeakSmartValue);
            if (audioRef.IsNull)
            {
                return null;
            }

            if (EditorUtils.System.getEvent(audioRef.Event.Path, out var eventDescr) != RESULT.OK || 
                eventDescr.getParameterDescriptionByName(ParamName, out var paramDescr) != RESULT.OK || 
                eventDescr.getParameterDescriptionCount(out var numParams) != RESULT.OK)
            {
                return null;
            }

            var labels = new string[(int)paramDescr.maximum + 1];
            for (int i = 0; i < paramDescr.maximum + 1; i++)
            {
                if (eventDescr.getParameterLabelByID(paramDescr.id, i, out var label) != RESULT.OK)
                {
                    continue;
                }
                labels[i] = label;
            }

            return labels;
        }
#endif
    }
}