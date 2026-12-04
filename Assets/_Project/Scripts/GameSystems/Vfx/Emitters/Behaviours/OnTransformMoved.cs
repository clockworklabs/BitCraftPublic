using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.VFX.Emitters
{
    public class OnTransformMoved : VFXSourceBehaviour
    {
        [SerializeField]
        private Transform transformToTrack;

        [SerializeField]
        private float moveSpeedThreshold = 0.1f;

        [SerializeField]
        private List<GameObject> enabledWhileMoving;

        [SerializeField]
        private List<GameObject> enabledWhileStationary;

        // When placing a building/vehicle, entity id is 0. Don't do updates on this.
        public override bool ListenForUpdates => EntityId != 0;

        private Vector3 WorldPos => transformToTrack != null ? transformToTrack.position : Transform.position;

        private Vector3 _lastPosition;
        private bool _wasMoving;
        private float _moveSpeedThresholdSq;

        private bool _isRealEntity;

        public override void OnEnable()
        {
            _lastPosition = WorldPos;
            _moveSpeedThresholdSq = moveSpeedThreshold * moveSpeedThreshold;
        }

        public override void OnDisable()
        {
        }

        public override void Update()
        {
            base.Update();

            var posDeltaSq = (WorldPos - _lastPosition).sqrMagnitude;
            _lastPosition = WorldPos;
            var isMoving = posDeltaSq > _moveSpeedThresholdSq;

            if (isMoving != _wasMoving)
            {
                _wasMoving = isMoving;

                foreach (var obj in enabledWhileMoving)
                {
                    obj.SetActive(isMoving);
                }
                foreach (var obj in enabledWhileStationary)
                {
                    obj.SetActive(!isMoving);
                }
            }
        }

        public override string GetDescription()
        {
            return "Enables or Disables meshes depending on whether a transform is moving or not. " +
                   "If the transform is null, then the transform on this GameObject is tracked.";
        }
    }
}