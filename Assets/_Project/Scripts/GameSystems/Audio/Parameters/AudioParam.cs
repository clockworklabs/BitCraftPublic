using FMOD.Studio;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Sirenix.OdinInspector;
using System;
using FMODUnity;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public class AudioParam
    {
        public enum Type
        {
            Float,
            String
        }

        [HideInInspector]
        public string ParamName;

        [SerializeReference]
        public ParamProvider Provider;

        [HideInInspector]
        public Type ParamType;

        public AudioParam(PARAMETER_DESCRIPTION paramDescr)
        {
            ParamName = paramDescr.name;

            if (paramDescr.flags.HasFlag(PARAMETER_FLAGS.LABELED))
                ParamType = Type.String;
            else
                ParamType = Type.Float;
        }

        public AudioParam(AudioParam other)
        {
            ParamName = other.ParamName;
            Provider = other.Provider.Clone();
            ParamType = other.ParamType;
        }
    }
}