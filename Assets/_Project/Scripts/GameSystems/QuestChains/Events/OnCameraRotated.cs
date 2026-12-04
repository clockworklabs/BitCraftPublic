using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCameraRotated : OnboardingEvent
    {
        public override string Description =>
            "Triggers when the player rotates the camera with either the mouse or keyboard";

        private Vector3? LastCameraPosition { get; set; }
        private float KeyboardDistanceSqr { get; set; }
        private float MouseDistanceSqr { get; set; }
        private CameraController Camera => CameraController.Instance;
        private Vector3 CameraPosition => Camera.transform.position;
        private bool _usedMouseRotation, _usedKeyboardRotation;

        public override void Activate()
        {
            base.Activate();
            Camera.OnRotated += OnCameraRotation;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Camera.OnRotated -= OnCameraRotation;
        }

        private void OnCameraRotation()
        {
            if (!LastCameraPosition.HasValue)
            {
                LastCameraPosition = CameraPosition;
                return;
            }

            var position = CameraPosition;
            var delta = (position - LastCameraPosition.Value).sqrMagnitude;

            LastCameraPosition = position;

            if (HotkeysActions.BasicControls.CameraPan.IsPressed())
            {
                MouseDistanceSqr += delta;
                if (MouseDistanceSqr < 60)
                {
                    return;
                }

                if (!_usedMouseRotation)
                {
                    _usedMouseRotation = true;
                }
            }
            else
            {
                var holdingKey = HotkeysActions.BasicControls.CameraRotate.IsPressed();
                if (holdingKey)
                {
                    KeyboardDistanceSqr += delta;
                    if (KeyboardDistanceSqr < 60)
                    {
                        return;
                    }

                    if (!_usedKeyboardRotation)
                    {
                        _usedKeyboardRotation = true;
                    }
                }
            }

            if (_usedKeyboardRotation || _usedMouseRotation)
            {
                TriggerEvent();
            }
        }
    }
}