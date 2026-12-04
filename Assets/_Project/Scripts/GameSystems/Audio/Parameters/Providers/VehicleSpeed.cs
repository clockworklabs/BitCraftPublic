using System;
using UnityEngine;

namespace BitCraft.Audio.Params
{
    [Serializable]
    public class DeployableSpeed : ParamProvider
    {
        public override string OutputDescription =>
            "Outputs 0 if the deployable isn't moving, and 1 if it is. Currently, deployables are either moving " +
            "or they're not, there's no acceleration. This value can have an acceleration time set to avoid " +
            "snapping between 0 and 1.";

        [SerializeField]
        private float accelerationTime = 0.4f;

        protected override float DefaultTickInterval => 0;

        private Vector3 _prevWorldPos;
        private float _output;

        protected override ParamProvider CreateClone()
        {
            var clone = new DeployableSpeed { accelerationTime = accelerationTime };
            return clone;
        }

        protected override void Start()
        {
            _prevWorldPos = Transform.position;
        }

        protected override void Update(float dt)
        {
            var outputDelta = accelerationTime > 0 ? dt * 1.0f / accelerationTime : 1;

            // Normally we'd use DeployableEntity.IsMoving - but all entities have IsMoving = false on hold-to-move. For now, just track transforms.
            var currentPos = Transform.position;
            var posDeltaSq = (currentPos - _prevWorldPos).sqrMagnitude;
            _prevWorldPos = currentPos;
            var hasMoved = posDeltaSq > 0.01f;

            outputDelta *= hasMoved ? 1 : -1;

            _output = Mathf.Clamp01(_output + outputDelta);
            SetParam(_output);
        }
    }
}