using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnCameraReset : OnboardingEvent
    {
        private CameraController Camera => CameraController.Instance;

        public override string Description => "Triggers when the player resets the camera.";

        public override void Activate()
        {
            base.Activate();
            Camera.OnReset += CameraReset;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Camera.OnReset -= CameraReset;
        }

        private void CameraReset()
        {
            TriggerEvent();
        }
    }
}