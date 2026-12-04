using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BitCraft.ScreenshotMode
{
    public class Cam_Flyover : CinemachineCameraController
    {
        private SmallHexTile _smallHexTilePosition;
        public float ASWDMovementSpeed = 1;
        private Vector3 _targetPosition;

        public int MoveDistanceThreshold = 5;

        public float DefaultDistanceFromPlayer = 50;
        public Vector3 DefaultRotation = new Vector3(90, 0, 0);
        public float PositionInterpolationDuration = 1f;

        public AnimationCurve AccelerationCurve;
        private float _accelerationT;
        private float _acceleration;
        public float AccelerationTimeMax = 1;

        protected override void HandleControls()
        {
            if (Keyboard.current.shiftKey.isPressed)
            {
                _accelerationT += Time.deltaTime;
                _accelerationT = Mathf.Min(_accelerationT, AccelerationTimeMax);
                _acceleration = AccelerationCurve.Evaluate(_accelerationT);
            }
            else if (_accelerationT > 0)
            {
                _accelerationT -= Time.deltaTime;
                _accelerationT = Mathf.Max(_accelerationT, 0);

                _acceleration = AccelerationCurve.Evaluate(_accelerationT);
            }

            if (Mouse.current.middleButton.wasPressedThisFrame)
            {
                Reset();
            }
            else
            {
                var mouseDelta = Mouse.current.delta.ReadValue();
                var scrollDelta = Mouse.current.scroll.ReadValue();
                var rightClickPressed = Mouse.current.rightButton.isPressed;
                var doMove = GetMovementAxis(out var movementAxis);

                var doRotate = rightClickPressed && mouseDelta != Vector2.zero;
                var doScroll = scrollDelta != Vector2.zero;

                if (doRotate)
                {
                    _rotation +=
                        new Vector3(mouseDelta.y * UserPrefs.CameraPanSensitivity * MouseSpeedModifier.x,
                            mouseDelta.x * UserPrefs.CameraPanSensitivity * MouseSpeedModifier.y, 0);

                    CameraFollowTarget.transform.eulerAngles = _rotation;
                }

                if (doScroll)
                {
                    _distance += scrollDelta.y * UserPrefs.MouseWheelSensitivity * ScrollSpeedModifier * _acceleration;
                    _distance = Mathf.Clamp(_distance, CameraDistanceMinMax.x, CameraDistanceMinMax.y);
                }

                _targetPosition += Quaternion.Euler(new Vector3(0, _rotation.y, 0)) * movementAxis * (ASWDMovementSpeed * _acceleration);
                var lerpedTargetPosition = _targetPosition;
                _followPosition = lerpedTargetPosition;

                //get terrain position at XZ position
                var floatHexTile = FloatHexTile.FromPosition(_followPosition, Dimensions.CurrentDimensionId);
                var elevation = TerrainChunks.GetElevation(floatHexTile.ParentSmallTile);

                _followPosition.y = Mathf.Max(elevation + LocalPositionMin.y, _distance);

                CameraFollowTarget.transform.position = _followPosition;

                UpdateGridPosition();
            }
        }

        private bool GetMovementAxis(out Vector3 axis)
        {
            var keyboard = Keyboard.current;
            axis = Vector3.zero;
            if (keyboard.dKey.isPressed)
            {
                axis.x += 1;
            }

            if (keyboard.aKey.isPressed)
            {
                axis.x -= 1;
            }

            if (keyboard.wKey.isPressed)
            {
                axis.z += 1;
            }

            if (keyboard.sKey.isPressed)
            {
                axis.z -= 1;
            }

            return axis != Vector3.zero;
        }

        public override void Reset()
        {
            _lookPosition = Player.Local.transform.position;
            _followPosition = Player.Local.transform.position;

            _rotation = DefaultRotation;
            _distance = _followPosition.y + DefaultDistanceFromPlayer;
            _followPosition.y = _distance;

            _targetPosition = _followPosition;
            CameraFollowTarget.transform.eulerAngles = _rotation;

            _accelerationT = 0;
            _acceleration = AccelerationCurve.Evaluate(_accelerationT);

            UpdateGridPosition();
        }

        private void UpdateGridPosition()
        {
            var floatHexTile = FloatHexTile.FromPosition(_followPosition, Dimensions.CurrentDimensionId);
            var smallHexTile = floatHexTile.ParentSmallTile;
            if (_smallHexTilePosition.DistanceTo(smallHexTile) < MoveDistanceThreshold) return;

            // Debug.Log($"{Player.Local.FloatCoordinates} => {floatHexTile}");
            RequestManager.Shared.MoveToTile(Player.Local.FloatCoordinates, floatHexTile, WorldPathFinder.MoveType.Walk,
                false, PositionInterpolationDuration);

            _smallHexTilePosition = smallHexTile;
        }

        protected override void OnCameraModeChanged(CameraManager.C_CameraMode cameraModePrev, CameraManager.C_CameraMode cameraMode)
        {
            base.OnCameraModeChanged(cameraModePrev, cameraMode);

            //enter
            if (cameraModePrev != cameraMode && cameraMode == CameraMode)
            {
                FloatingOriginManager.OriginShifted += OnOriginShifted;
                HideLocalCharacterRenderers();
            }
            //exit
            else if (cameraModePrev == CameraMode)
            {
                FloatingOriginManager.OriginShifted -= OnOriginShifted;
                ShowLocalCharacterRenderers();
            }
        }

        private void OnOriginShifted(Vector3 offsetDelta)
        {
            if (!_active) return;

            ToggleDampening(false);
            StartCoroutine(ResetDampeningCo());

            _lookPosition += offsetDelta;
            _followPosition += offsetDelta;
            _targetPosition += offsetDelta;

            CameraFollowTarget.transform.position = _followPosition;
            VirtualCamera.transform.position = _followPosition;
        }

        private Dictionary<int, bool> _previouslyEnabledLocalCharacterRenderers = new();

        private void HideLocalCharacterRenderers()
        {
            _previouslyEnabledLocalCharacterRenderers.Clear();
            foreach (var rend in Player.Local.GetComponentsInChildren<Renderer>())
            {
                _previouslyEnabledLocalCharacterRenderers[rend.gameObject.GetInstanceID()] = rend.enabled;
                rend.enabled = false;
            }
        }

        private void ShowLocalCharacterRenderers()
        {
            foreach (var rend in Player.Local.GetComponentsInChildren<Renderer>())
            {
                if (_previouslyEnabledLocalCharacterRenderers.TryGetValue(rend.gameObject.GetInstanceID(),
                        out var previouslyEnabled))
                {
                    rend.enabled = previouslyEnabled;
                }
            }
        }
    }
}