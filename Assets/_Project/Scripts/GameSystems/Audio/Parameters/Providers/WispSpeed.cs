using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using BitCraft.Onboarding;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public class WispSpeed : ParamProvider
    {
        public override string OutputDescription => "Returns Wisp's current speed, where 0 is stationary and 1 is his max speed.";
        protected override float DefaultTickInterval => 0f;

        protected override ParamProvider CreateClone()
        {
            return new Velocity();
        }

        protected override void Start()
        {
        }

        protected override void Update(float dt)
        {
            SetParam(Companion.GetSpeedFactor());
        }
    }
}