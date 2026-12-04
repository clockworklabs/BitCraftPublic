using FMODUnity;
using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Security.Policy;
using System.Xml.Serialization;

#if UNITY_EDITOR
#endif
#if UNITY_EDITOR && ODIN_INSPECTOR
using Sirenix.OdinInspector.Editor;
#endif

namespace BitCraft.Audio.Params
{
    [Serializable]
    public abstract class ParamProvider
    {
        [HideInInspector]
        public string ParamName;

        [HideInInspector]
        public AudioParam.Type ParamType;

        [ShowInInspector, DisplayAsString(false), HideLabel, PropertyOrder(-1), BoxGroup("Info")]
        public string OutputDescText { get { return OutputDescription; } set { } }

        [Range(0, 5)]
        [SerializeField]
        [SuffixLabel("sec")]
        [LabelText("Tick every")]
        protected float tickInterval;
        
        [BoxGroup("Float Param", VisibleIf = "@this.ParamType == AudioParam.Type.Float && UnityEngine.Application.isPlaying")]
        [ShowInInspector, HorizontalGroup("Float Param/Top")]
        public float FloatParam { get; private set; }
        
        [ShowInInspector, HorizontalGroup("Float Param/Top"), LabelText("Override")]
        private bool EnableFloatOverride { get; set; }

        [ShowInInspector, BoxGroup("Float Param"), PropertyRange(0, 1), ShowIf(nameof(EnableFloatOverride))]
        private float OverrideFloat { get; set; }

        [BoxGroup("String Param", VisibleIf = "@this.ParamType == AudioParam.Type.String && UnityEngine.Application.isPlaying")]
        [ShowInInspector, HorizontalGroup("String Param/Top")]
        public string StringParam { get; private set; }
        
        [ShowInInspector, HorizontalGroup("String Param/Top"), LabelText("Override")]
        private bool EnableStringOverride { get; set; }

        [ShowInInspector, BoxGroup("String Param"), ShowIf(nameof(EnableStringOverride))]
        private string OverrideString { get; set; }

        [ShowInInspector, HideInEditorMode]
        public ulong EntityID { get; private set; }

        [ShowInInspector, HideInEditorMode]
        public Transform Transform { get; private set; }
        
        

        public bool Enabled { get; set; }
        public bool IsDirty { get; set; }

        protected bool hasEntityID => EntityID > 0;

        public abstract string OutputDescription { get; }
        protected abstract float DefaultTickInterval { get; }

        private float accumulatedTime = 0;

        public ParamProvider()
        {
            tickInterval = DefaultTickInterval;
        }

        public ParamProvider Clone()
        {
            var clone = CreateClone();

            clone.ParamName = ParamName;
            clone.tickInterval = tickInterval;
            clone.ParamType = ParamType;

            return clone;
        }

        public void Initialize(Transform transform, ulong entityID)
        {
            this.Transform = transform;
            this.EntityID = entityID;

            OnEnabled();
            Start();
        }

        public void SetFields(Transform transform, ulong entityID)
        {
            this.Transform = transform;
            this.EntityID = entityID;
        }

        public void Update()
        {
            accumulatedTime += Time.deltaTime;
            if (accumulatedTime > tickInterval)
            {
                Update(accumulatedTime);
                accumulatedTime = 0;
            }
            
            #if UNITY_EDITOR
            if (EnableFloatOverride)
            {
                SetParam(OverrideFloat);
            }

            if (EnableStringOverride)
            {
                SetParam(OverrideString);
            }
            #endif
        }

        public void SetEnabled(bool enabled)
        {
            bool changed = enabled != Enabled;

            Enabled = enabled;

            if (!changed)
                return;

            if (Enabled)
                OnEnabled();
            else
                OnDisabled();
        }

        protected abstract ParamProvider CreateClone();
        protected abstract void Start();
        protected abstract void Update(float dt);

        protected virtual void OnEnabled() { }

        protected virtual void OnDisabled() { }

        protected void SetParam(float value)
        {
            FloatParam = value;
            IsDirty = true;
        }

        protected void SetParam(string value)
        {
            StringParam = value;
            IsDirty = true;
        }

#if UNITY_EDITOR && ODIN_INSPECTOR
        [OnInspectorInit]
        [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "IDE0051:Remove unused private members", Justification = "Odin")]
        private void DetectParamNameAndType(InspectorProperty prop)
        {
            bool alreadyPopulated = ParamName != null && ParamName.Length > 0;
            if (alreadyPopulated)
                return;

            // Iterate upwards to find a parent of type AudioParam, then populate ParamName.

            var current = prop;
            while(current != null)
            {
                if(current.ValueEntry != null && current.ValueEntry.WeakSmartValue is AudioParam)
                {
                    ParamName = ((AudioParam)current.ValueEntry.WeakSmartValue).ParamName;
                    ParamType = ((AudioParam)current.ValueEntry.WeakSmartValue).ParamType;
                }
                current = current.Parent;
            }
        }
#endif
    }
}