using System;

namespace BitCraft
{
    public static class BackgroundModeManager
    {
        public static event Action<bool> Toggled;

        public static bool IsEnabled { get; private set; }

        public static void Enable()
        {
            if (IsEnabled)
            {
                return;
            }

            CameraController.Instance.ToggleRendering(false);
            MouseHover.Shared.enabled = false;
            AtmosphericManager.Shared.enabled = false;
            LocalPlayerAction.BlockMovement = true;

            IsEnabled = true;
            Toggled?.Invoke(true);
        }

        public static void Disable()
        {
            if (!IsEnabled)
            {
                return;
            }

            CameraController.Instance.ToggleRendering(true);
            AtmosphericManager.Shared.enabled = true;
            MouseHover.Shared.enabled = true;
            LocalPlayerAction.BlockMovement = false;

            IsEnabled = false;
            Toggled?.Invoke(false);
        }

        public static void Toggle()
        {
            if (IsEnabled)
            {
                Disable();
                return;
            }

            Enable();
        }
    }
}