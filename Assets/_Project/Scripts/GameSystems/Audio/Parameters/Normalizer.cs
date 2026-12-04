using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public struct Normalizer
    {
        public enum Type
        {
            None,
            Linear01,
            Curve
        }

        [LabelText("Normalize")]
        public Type NormalizationType;

        [ShowIf("@this.NormalizationType == Normalizer.Type.Linear01")]
        [HorizontalGroup("MinMax")]
        [LabelText("Min"), LabelWidth(40)]
        public float LinearMin;

        [ShowIf("@this.NormalizationType == Normalizer.Type.Linear01")]
        [HorizontalGroup("MinMax")]
        [LabelText("Max"), LabelWidth(40)]
        public float LinearMax;

        [ShowIf("@this.NormalizationType == Normalizer.Type.Curve")]
        public AnimationCurve Curve;

        public float Normalize(float rawValue)
        {
            return NormalizationType switch
            {
                Type.None => rawValue,
                Type.Linear01 => Mathf.InverseLerp(LinearMin, LinearMax, rawValue),
                Type.Curve => Curve.Evaluate(rawValue),
                _ => throw new NotImplementedException(),
            };
        }

        /// <summary>
        /// For example: "Outputs [valueName] scaled from 0 - 1, 0 for when its below [min] and 1 above [max], and scaled in between."
        /// </summary>
        public string GetOutputString(string valueName)
        {
            return NormalizationType switch
            {
                Type.None => $"Outputs the raw {valueName}.",

                Type.Linear01 => $"Outputs {valueName} scaled from 0 - 1, 0 for when its below {LinearMin} and 1 above {LinearMax}, and scaled in between.",

                Type.Curve => $"Outputs {valueName} scaled according to the given curve.",

                _ => throw new NotImplementedException(),
            };
        }
    }
}