using BitCraft.UI;

namespace BitCraft
{
    public class MobileGestures : CameraGestures
    {
        private PanRecognizer PanRecognizer { get; } = new PanRecognizer();
        private PinchRecognizer PinchRecognizer { get; } = new PinchRecognizer();

        private bool HadPointerDown { get; set; }

        protected void OnEnable()
        {
            GameInputManager.Shared.Register(HandleInput);

            PinchRecognizer.OnRecognized += HandlePinchGesture;
            PanRecognizer.OnRecognized += HandlePanGesture;
        }

        protected void OnDisable()
        {
            if (GameInputManager.Shared != null)
            {
                GameInputManager.Shared.Unregister(HandleInput);
            }

            PinchRecognizer.OnRecognized -= HandlePinchGesture;
            PanRecognizer.OnRecognized -= HandlePanGesture;
        }

        private bool HandleInput()
        {
            if (RishInput.HasPointerDown)
            {
                HadPointerDown = true;
                return false;
            }

            if (HadPointerDown)
            {
                HadPointerDown = false;
                return false;
            }

            PinchRecognizer.Handle();

            var handled = PanRecognizer.Handle();
            return handled;
        }

        private void HandlePinchGesture()
        {
            RaiseZoom(PinchRecognizer.Velocity);
        }

        private void HandlePanGesture()
        {
            RaisePan(-PanRecognizer.Velocity, false);
        }
    }
}