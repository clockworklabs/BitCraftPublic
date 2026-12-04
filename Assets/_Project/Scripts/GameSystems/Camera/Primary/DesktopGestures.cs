using BitCraft.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BitCraft
{
    public class DesktopGestures : CameraGestures
    {
        public static DesktopGestures Instance { get; private set; }

        private MiddleClickPanRecognizer PanRecognizer { get; } = new MiddleClickPanRecognizer();

        private Vector2 _cameraInput;

        void Awake()
        {
            Instance = this;
        }

        protected void OnEnable()
        {
            GameInputManager.Shared.Register(HandleInput);

            PanRecognizer.OnRecognized += HandlePanGesture;
            PanRecognizer.OnSingleClick += OnCameraReset;
        }

        protected void OnDisable()
        {
            if (GameInputManager.Shared != null)
            {
                GameInputManager.Shared.Unregister(HandleInput);
            }

            PanRecognizer.OnRecognized -= HandlePanGesture;
            PanRecognizer.OnSingleClick -= OnCameraReset;
        }

        public bool HandleInput()
        {
            float zoomDelta = 0f;
            if (!RishInput.HasKeyboardFocus)
            {
                var panVelocity = Vector2.zero;
                var panning = false;
                float horizontalInput, verticalInput;

                var xMultiplier = UserPrefs.InvertedXAxis ? -1f : 1f;
                var yMultiplier = UserPrefs.InvertedYAxis ? -1f : 1f;
                if (UserPrefs.CameraPanSmoothing.Value)
                {
                    _cameraInput = Vector3.Lerp(_cameraInput, HotkeysActions.BasicControls.CameraRotate.ReadValue<Vector2>(), Time.deltaTime * 5f);
                }
                else
                {
                    _cameraInput = HotkeysActions.BasicControls.CameraRotate.ReadValue<Vector2>() * 0.3f;
                }
                horizontalInput = -_cameraInput.x * xMultiplier;
                verticalInput = -_cameraInput.y * -yMultiplier;
                zoomDelta = Input.mouseScrollDelta.y;

                if (!Mathf.Approximately(horizontalInput, 0))
                {
                    panVelocity.x = horizontalInput;
                    panning = true;
                }

                if (!Mathf.Approximately(verticalInput, 0))
                {
                    panVelocity.y = verticalInput;
                    panning = true;
                }

                if (panning)
                {
                    RaisePan(panVelocity * 25, true);
                }
            }

            if (!RishInput.HasPointerOver() && !Mathf.Approximately(zoomDelta, 0))
            {
                RaiseZoom(zoomDelta * 0.01f);
            }

            PanRecognizer.Handle();

            return false;
        }

        private void HandlePanGesture()
        {
            RaisePan(PanRecognizer.Velocity, false);
        }

        private void OnCameraReset()
        {
            if (Player.Local.State.CanResetCamera())
            {
                MainSceneController.Shared.CameraController.ResetWorldCamera();
            }
        }
    }
}