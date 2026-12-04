using BitCraft.Audio.Params;
using FMODUnity;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio
{
    [Serializable]
    public struct AudioReference
    {
        [InlineProperty]
        [LabelWidth(100)]
        [HorizontalGroup("Event")]
        public EventReference Event;

        [ShowIf("ParamsEnabled")]
        [InlineButton("RefreshParams", "", Icon = SdfIconType.ArrowClockwise)]
        [ListDrawerSettings(ListElementLabelName = "ParamName")]
        public List<AudioParam> Params;

        [HideInInspector]
        public bool ParamsEnabled;

        public bool IsNull => Event.IsNull;

        public AudioReference(EventReference eventReference)
        {
            Event = eventReference;
            ParamsEnabled = false;
            Params = null;
        }

        public AudioReference(string eventPath)
        {
            Event = new EventReference();
            try
            {
                Event = RuntimeManager.PathToEventReference(eventPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"Error in audio when converting path to event reference: {e}");
            }

            ParamsEnabled = false;
            Params = null;
        }

        public AudioReference(FMOD.GUID eventGuid)
        {
            Event = new EventReference { Guid = eventGuid };
            ParamsEnabled = false;
            Params = null;
        }

        public AudioReference(AudioReference other)
        {
            Event = other.Event;
            ParamsEnabled = other.ParamsEnabled;

            Params = new();
            foreach (AudioParam param in other.Params)
                Params.Add(new AudioParam(param));
        }

        public void InstantiateParamProviders(List<ParamProvider> providers, Transform transform = null, ulong entityID = 0)
        {
            if (ParamsEnabled)
            {
                foreach (AudioParam param in Params)
                {
                    ParamProvider clone = null;
                    if (param.Provider != null)
                    {
                        clone = param.Provider.Clone();
                        clone.Initialize(transform, entityID);
                    }

                    providers.Add(clone);
                }
            }
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [Button("", Icon = SdfIconType.Trash, DisplayParameters = false), HorizontalGroup("Event", width: 20)]
        private void Clear(InspectorProperty property)
        {
            var target = property.SerializationRoot?.ValueEntry?.WeakSmartValue as UnityEngine.Object;
            if (target != null)
            {
                Undo.RecordObject(target, "Clear Event");
            }
            Event = new EventReference();
            if (target != null)
            {
                EditorUtility.SetDirty(target);
            }
        }
        
        [HorizontalGroup("Event", width: 70)]
        [Button("Params")]
        [GUIColor("GetButtonColor")]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin button")]
        private void ToggleParams()
        {
            ParamsEnabled = !ParamsEnabled;

            if(ParamsEnabled)
            {
                if(Params == null || Params.Count == 0)
                    RefreshParams();
            }
        }

        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private Color GetButtonColor()
        {
            return ParamsEnabled ? new Color(0, 1.0f, 0) : new Color(1,.5f,.5f);
        }

        private void RefreshParams()
        {
            Params = new();

            if(Event.IsNull)
                return;

            EditorUtils.LoadPreviewBanks();

            EditorUtils.System.getEventByID(Event.Guid, out var eventDescr);
            eventDescr.getParameterDescriptionCount(out int paramCount);

            for (int i = 0; i < paramCount; i++)
            {
                eventDescr.getParameterDescriptionByIndex(i, out var paramDescr);

                bool isGlobal = paramDescr.flags.HasFlag(FMOD.Studio.PARAMETER_FLAGS.GLOBAL);
                bool isAuto = paramDescr.flags.HasFlag(FMOD.Studio.PARAMETER_FLAGS.AUTOMATIC); // e.g. Distance from listener: FMOD automatically calcs this.

                if (!isGlobal && !isAuto)
                    Params.Add(new AudioParam(paramDescr));
            }

            EditorUtils.UnloadPreviewBanks();
        }
#endif
    }
}