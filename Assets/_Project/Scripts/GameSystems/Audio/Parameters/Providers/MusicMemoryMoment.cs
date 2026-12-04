using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    public class MusicMemoryMoment : ParamProvider
    {
        public override string OutputDescription => "Outputs the current memory moment.";

        protected override float DefaultTickInterval => 1.0f;
        protected override ParamProvider CreateClone()
        {
            return new MusicMemoryMoment();
        }

        protected override void Start()
        {
        }

        protected override void OnEnabled()
        {
            base.OnEnabled();
            MemoryMomentDetector.OnMemoryMomentStart += OnMemoryMomentStart;
        }

        protected override void OnDisabled()
        {
            base.OnDisabled();
            MemoryMomentDetector.OnMemoryMomentStart -= OnMemoryMomentStart;
        }

        protected override void Update(float dt)
        {
        }

        private void OnMemoryMomentStart(MemoryMomentDetector.MomentType moment)
        {
            SetParam(moment.ToString());
        }
    }
}