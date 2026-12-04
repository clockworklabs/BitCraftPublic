using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BitCraft.ScreenshotMode
{
    public class Cam_ScreenshotMode : CinemachineCameraController
    {
        [SerializeField]
        private Volume Volume;

        private DepthOfField _depthOfField;
        private DepthOfField DepthOfField
        {
            get
            {
                if (_depthOfField == null)
                {
                    Volume.profile.TryGet(out _depthOfField);
                }

                return _depthOfField;
            }
        }

        private float _dofFocalLength;
        public float DefaultDepthOfFieldFocalLength = 60f;

        public Vector2 MinMaxFocalLength = new Vector2(0, 300);
        public float DepthOfFieldFocalLengthScrollModifier = -0.05f;

        public float DepthOfFieldFocusDistanceOffset = -1;
        public float DepthOfFieldFocusDistanceLerpSpeed = .1f;

        public GameObject LookTargetRenderer;
        private float _depthOfFieldFocusDistance;

        protected override void HandleControls()
        {
            var mouseDelta = Mouse.current.delta.ReadValue();
            var scrollDelta = Mouse.current.scroll.ReadValue();
            var rightClickPressed = Mouse.current.rightButton.isPressed;
            var middleMousePressed = Mouse.current.middleButton.wasPressedThisFrame;

            var doRotate = rightClickPressed && mouseDelta != Vector2.zero;
            var doScroll = scrollDelta != Vector2.zero;
            var altDown = Keyboard.current.altKey.isPressed;
            if (LookTargetRenderer.activeSelf != altDown)
            {
                LookTargetRenderer.SetActive(altDown);
            }

            //lerp dof focus distance
            if (!Mathf.Approximately(DepthOfField.focusDistance.value, _depthOfFieldFocusDistance))
            {
                ApplyDepthOfFieldFocusDistance();
            }

            if (!middleMousePressed && !doRotate && !doScroll) return;

            if (middleMousePressed)
            {
                Reset();
            }
            else
            {
                //Alternate movement
                if (altDown)
                {
                    //Offset look
                    if (doRotate)
                    {
                        var offset = mouseDelta * (UserPrefs.CameraPanSensitivity * LookOffsetSpeedModifier);
                        _lookOffset += new Vector3(offset.x, offset.y, 0);
                        CameraLookTarget.transform.position = _lookPosition + Quaternion.Euler(new Vector3(0, _rotation.y, 0)) * _lookOffset;
                        UpdateFocusDistance();
                    }

                    //Change DoF
                    if (doScroll)
                    {
                        _dofFocalLength += scrollDelta.y * UserPrefs.MouseWheelSensitivity * DepthOfFieldFocalLengthScrollModifier;
                        ApplyDepthOfField();
                    }
                }
                //Regular movement
                else
                {
                    if (doRotate)
                    {
                        _rotation += new Vector3(mouseDelta.y * UserPrefs.CameraPanSensitivity * MouseSpeedModifier.x,
                            mouseDelta.x * UserPrefs.CameraPanSensitivity * MouseSpeedModifier.y, 0);

                        //set look position
                        _lookOffset = _originalLookOffset;
                        _lookPosition = Player.Local.transform.position + OriginalLookPositionOffset;
                        CameraLookTarget.transform.position = _lookPosition + Quaternion.Euler(new Vector3(0, _rotation.y, 0)) * _lookOffset;
                    }

                    if (doScroll)
                    {
                        _distance += scrollDelta.y * UserPrefs.MouseWheelSensitivity * ScrollSpeedModifier;
                        _distance = Mathf.Clamp(_distance, CameraDistanceMinMax.x, CameraDistanceMinMax.y * 3);
                    }

                    _followPosition = _lookPosition + Quaternion.Euler(_rotation) * Vector3.back * _distance;

                    //get terrain position at XZ position
                    var floatHexTile = FloatHexTile.FromPosition(_followPosition, Dimensions.CurrentDimensionId);
                    var elevation = TerrainChunks.GetElevation(floatHexTile.ParentSmallTile);

                    _followPosition.y = Mathf.Max(elevation + LocalPositionMin.y, _followPosition.y);

                    CameraFollowTarget.transform.position = _followPosition;
                    UpdateFocusDistance();
                }
            }
        }

        private void ApplyDepthOfFieldFocusDistance()
        {
            DepthOfField.focusDistance.Override(Mathf.Lerp(DepthOfField.focusDistance.value,
                _depthOfFieldFocusDistance + DepthOfFieldFocusDistanceOffset,
                DepthOfFieldFocusDistanceLerpSpeed));
            DirtyVolumeProfile();
        }

        private void ApplyDepthOfField()
        {
            _dofFocalLength = Mathf.Clamp(_dofFocalLength, MinMaxFocalLength.x, MinMaxFocalLength.y);

            DepthOfField.focalLength.Override(_dofFocalLength);

            if (_dofFocalLength <= MinMaxFocalLength.x)
            {
                if (DepthOfField.mode.value != DepthOfFieldMode.Off)
                {
                    DepthOfField.mode.Override(DepthOfFieldMode.Off);
                }
            }
            else if (DepthOfField.mode.value != DepthOfFieldMode.Bokeh)
            {
                DepthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            }

            DirtyVolumeProfile();
        }

        private void DirtyVolumeProfile()
        {
            Volume.profile.isDirty = true;
        }

        private void UpdateFocusDistance()
        {
            _depthOfFieldFocusDistance = Vector3.Distance(_followPosition, _lookPosition);
        }

        public override void Reset()
        {
            base.Reset();

            ResetDepthOfField();
        }

        private void ResetDepthOfField()
        {
            _dofFocalLength = DefaultDepthOfFieldFocalLength;
            DepthOfField.focalLength.Override(_dofFocalLength);

            UpdateFocusDistance();
            ApplyDepthOfFieldFocusDistance();
            ApplyDepthOfField();
        }
    }
}