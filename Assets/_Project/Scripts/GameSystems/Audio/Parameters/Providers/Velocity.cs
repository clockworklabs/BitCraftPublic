using Sirenix.OdinInspector;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public class Velocity : ParamProvider
    {
        [SerializeField, InlineProperty, HideLabel]
        private Normalizer normalizer = new Normalizer { NormalizationType = Normalizer.Type.Linear01, LinearMax = 30 };

        private const float velocityForTeleport = 1000.0f; // If an entity exceeds this velocity in a frame, we'll count that as a teleport.

        private Vector3 prevPosition;

        public override string OutputDescription => normalizer.GetOutputString("velocity");

        protected override float DefaultTickInterval => 0f;

        protected override ParamProvider CreateClone()
        {
            var clone = new Velocity();

            clone.normalizer = normalizer;

            return clone;
        }

        protected override void Start()
        {
            prevPosition = Transform.position;
        }

        protected override void OnEnabled()
        {
            base.OnEnabled();
            prevPosition = Transform.position;
        }

        protected override void Update(float dt)
        {
            var newPos = Transform.position;

            var diff = newPos - prevPosition;
            float distance = diff.magnitude;

            float vel = distance / dt;
            if (vel >= velocityForTeleport)
                vel = 0;

            SetParam(normalizer.Normalize(vel));

            prevPosition = newPos;
        }
    }
}