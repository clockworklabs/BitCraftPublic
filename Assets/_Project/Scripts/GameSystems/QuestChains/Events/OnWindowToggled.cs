using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnWindowToggled : OnboardingEvent
    {
        public override string Description => "Triggers when the player opens or closes a particular modal window.";

        [SerializeField, ToggleButtons("Open", "Close", true), HorizontalGroup, HideLabel]
        private bool open;

        [SerializeField, HorizontalGroup, HideLabel]
        private ModalType window;

        private bool _wasOpen;

        public override void Activate()
        {
            base.Activate();
            _wasOpen = UIState.IsOpen(window);
            UIState.OnModalsStateChanged += OnWindowsChange;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            UIState.OnModalsStateChanged -= OnWindowsChange;
        }

        private void OnWindowsChange()
        {
            var isOpen = UIState.IsOpen(window);
            var changed = isOpen != _wasOpen;
            _wasOpen = isOpen;

            if (changed && isOpen == open)
            {
                TriggerEvent();
            }
        }
    }
}