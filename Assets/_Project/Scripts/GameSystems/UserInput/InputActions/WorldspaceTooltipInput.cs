using System;
using UnityEngine.InputSystem;

namespace BitCraft
{
    public static class WorldspaceTooltipInput
    {
        public static event Action<bool> OnActiveChanged;
        public static bool IsActive { get; private set; }

        private static bool _isToggledOn;
        private static bool _isHeldDown;

        static WorldspaceTooltipInput()
        {
            HotkeysActions.Hotkeys.ShowWorldspaceTooltipsToggle.performed += ShowWorldspaceTooltipsToggle_OnPerformed;
            HotkeysActions.Hotkeys.ShowWorldspaceTooltipsHold.performed += ShowWorldspaceTooltipsHold_OnPerformed;
            HotkeysActions.Hotkeys.ShowWorldspaceTooltipsHold.canceled += ShowWorldspaceTooltipsHold_OnCanceled;
        }

        private static void ShowWorldspaceTooltipsToggle_OnPerformed(InputAction.CallbackContext context) => Toggle();

        private static void ShowWorldspaceTooltipsHold_OnPerformed(InputAction.CallbackContext context)
        {
            _isHeldDown = true;
            OnToggledOnOrHeldDown();
        }

        private static void ShowWorldspaceTooltipsHold_OnCanceled(InputAction.CallbackContext context)
        {
            _isHeldDown = false;
            OnToggledOnOrHeldDown();
        }

        public static void Toggle()
        {
            _isToggledOn = !_isToggledOn;
            OnToggledOnOrHeldDown();
        }

        private static void OnToggledOnOrHeldDown()
        {
            if ((_isToggledOn && !_isHeldDown) || (!_isToggledOn && _isHeldDown))
            {
                IsActive = true;
                OnActiveChanged?.Invoke(true);
            }
            else if (!_isToggledOn && !_isHeldDown)
            {
                IsActive = false;
                OnActiveChanged?.Invoke(false);
            }
        }
    }
}