using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCameraZoomed : OnboardingEvent
    {
        private CameraController Camera => CameraController.Instance;
        private Vector3 CameraPosition => Camera.transform.position;
        private PlayerActionController PlayerAction => PlayerActionController.Shared;

        private Vector3? _lastCameraPosition;
        private float _distanceSqr;

        public override string Description => "Triggers when the player zooms the camera.";

        public override void Activate()
        {
            base.Activate();
            Camera.OnZoomed += OnCameraZoom;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Camera.OnZoomed -= OnCameraZoom;
        }

        private void OnCameraZoom()
        {
            if (!_lastCameraPosition.HasValue)
            {
                _lastCameraPosition = CameraPosition;
                return;
            }

            var position = CameraPosition;
            var delta = (position - _lastCameraPosition.Value).sqrMagnitude;

            _distanceSqr += delta;

            _lastCameraPosition = position;

            if (!(_distanceSqr >= 40))
            {
                return;
            }

            TriggerEvent();
        }
    }
}