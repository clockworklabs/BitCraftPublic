using System.Collections;
using Cinemachine;
using UnityEngine;

namespace BitCraft
{
    public class CinemachineCameraController : MonoBehaviour
    {
        public GameObject CameraLookTarget;
        public GameObject CameraFollowTarget;
        protected bool _active;
        protected float _distance;
        protected Vector3 _rotation;

        public Vector2 MouseSpeedModifier = new(-.1f, .1f);
        public float ScrollSpeedModifier = .1f;
        public float LookOffsetSpeedModifier = .05f;
        public float FollowOffsetSpeedModifier = .05f;

        public CinemachineVirtualCamera VirtualCamera;
        protected CinemachineComposer _cameraLookComposer;
        protected CinemachineTransposer _cameraFollowTransposer;

        public Vector3 LocalPositionMin = new(0, 1, 0);
        public Vector2 CameraDistanceMinMax = new(10, 100);
        public Vector2 FollowOffsetDistanceMinMax = new(0, 100);

        protected Vector3 _lookPosition;
        protected Vector3 _followPosition;

        protected Vector3 _originalLookOffset;
        protected Vector3 _originalFollowOffset;

        protected Vector3 _lookOffset = new(0, 5, 0);
        protected Vector3 _followOffset = new(0, 0, 0);

        protected Vector3 _transposerDampening;
        protected Vector3 _composerDampening;

        public CameraManager.C_CameraMode CameraMode;
        public LayerMask CullingMask;

        public Vector3 OriginalLookPositionOffset = new Vector3(0, 5, 0);

        public void OnEnable()
        {
            CameraManager.OnCameraModeChanged += OnCameraModeChanged;
        }

        public void OnDisable()
        {
            CameraManager.OnCameraModeChanged -= OnCameraModeChanged;
        }

        public void Start()
        {
            _cameraLookComposer = VirtualCamera.GetCinemachineComponent<CinemachineComposer>();
            if (_cameraLookComposer != null)
            {
                _originalLookOffset = _lookOffset = OriginalLookPositionOffset;
                _composerDampening = new Vector3(_cameraLookComposer.m_HorizontalDamping,
                    _cameraLookComposer.m_VerticalDamping, 0);
            }

            _cameraFollowTransposer = VirtualCamera.GetCinemachineComponent<CinemachineTransposer>();
            if (_cameraFollowTransposer != null)
            {
                _originalFollowOffset = _followOffset = _cameraFollowTransposer.m_FollowOffset;

                _transposerDampening = new Vector3(_cameraFollowTransposer.m_XDamping, _cameraFollowTransposer.m_YDamping,
                    _cameraFollowTransposer.m_ZDamping);
            }
        }

        private void Update()
        {
            if (!_active) return;

            HandleControls();
        }

        protected virtual void HandleControls()
        {

        }

        protected virtual void OnCameraModeChanged(CameraManager.C_CameraMode cameraModePrev, CameraManager.C_CameraMode cameraMode)
        {
            var isCamera = cameraMode == CameraMode;
            SetActive(isCamera);

            if (cameraModePrev != cameraMode)
            {
                if (CullingMask != 0)
                {
                    //enter
                    if (cameraMode == CameraMode)
                    {
                        CameraController.Instance.SetCullingMask(CullingMask);
                    }
                    //exit
                    else if (cameraModePrev == CameraMode)
                    {
                        CameraController.Instance.SetCullingMaskWorld();
                    }
                }
            }

            if (!isCamera) return;

            Reset();

            //toggle dampening off for quick cut
            ToggleDampening(false);
            StartCoroutine(ResetDampeningCo());
        }

        protected IEnumerator ResetDampeningCo()
        {
            yield return new WaitForEndOfFrame();
            ToggleDampening(true);
        }

        protected void ToggleDampening(bool enable)
        {
            if (_cameraFollowTransposer != null)
            {
                _cameraFollowTransposer.m_XDamping = enable ? _transposerDampening.x : 0;
                _cameraFollowTransposer.m_YDamping = enable ? _transposerDampening.y : 0;
                _cameraFollowTransposer.m_ZDamping = enable ? _transposerDampening.z : 0;
            }

            if (_cameraLookComposer != null)
            {
                _cameraLookComposer.m_HorizontalDamping = enable ? _composerDampening.x : 0;
                _cameraLookComposer.m_VerticalDamping = enable ? _composerDampening.y : 0;
            }
        }

        public virtual void SetActive(bool active)
        {
            _active = active;
        }

        public virtual void Reset()
        {
            _lookPosition = Player.Local.transform.position + OriginalLookPositionOffset;
            _followPosition = CameraController.Instance.transform.position;

            if (CameraFollowTarget != null)
            {
                CameraFollowTarget.transform.position = _followPosition;
            }

            _distance = Vector3.Distance(_lookPosition, _followPosition);
            _rotation = CameraController.Instance.transform.rotation.eulerAngles;

            _lookOffset = _originalLookOffset;

            if (_cameraFollowTransposer != null)
            {
                _cameraFollowTransposer.m_FollowOffset = _followOffset = _originalFollowOffset;
            }

            if (CameraLookTarget != null)
            {
                CameraLookTarget.transform.position = _lookPosition + Quaternion.Euler(new Vector3(0, _rotation.y, 0)) * _lookOffset;
            }
        }
    }
}