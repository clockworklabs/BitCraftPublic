using System;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Helps detect whether a transform is moving or not for a certain given time (default 0.5sec).
    /// </summary>
    public class MoveDetector
    {
        private Transform _transform;
        private float _moveDetectTime;
        private float _stopDetectTime;
        private Vector3 _prevPos;
        private float _isMovingFactor;

        private const float VelocitySmoothTime = 0.2f;
        public delegate void MoveStateChangeHandler(bool isMoving);
        public event MoveStateChangeHandler OnMoveStateChanged;
        public bool IsMoving { get; private set; }
        public Vector3 SmoothedVelocity { get; private set; }
        public Transform Transform => _transform;

        public MoveDetector(Transform transformToTrack, float moveDetectTime = 0.2f, float stopDetectTime = 0.2f)
        {
            _transform = transformToTrack;
            _moveDetectTime = moveDetectTime;
            _stopDetectTime = stopDetectTime;
        }

        public void Update(float deltaTime)
        {
            var currentPos = _transform.position;
            var posDelta = currentPos - _prevPos;

            var currentVel = posDelta / deltaTime;
            SmoothedVelocity = Vector3.Lerp(SmoothedVelocity, currentVel, deltaTime / VelocitySmoothTime);

            var posDeltaSq = posDelta.sqrMagnitude;
            _prevPos = currentPos;
            var hasMoved = posDeltaSq > 0.001f;

            var detectTime = hasMoved ? _moveDetectTime : _stopDetectTime;
            if (detectTime > 0f)
            {
                _isMovingFactor += (hasMoved ? deltaTime : -deltaTime) / detectTime;
            }
            else
            {
                _isMovingFactor = hasMoved ? 1.0f : 0.0f;
            }

            _isMovingFactor = Mathf.Clamp01(_isMovingFactor);

            if (_isMovingFactor >= 1.0f && !IsMoving)
            {
                IsMoving = true;
                OnMoveStateChanged?.Invoke(true);
            }

            if (_isMovingFactor <= 0.0f && IsMoving)
            {
                IsMoving = false;
                OnMoveStateChanged?.Invoke(false);
            }
        }
    }
}