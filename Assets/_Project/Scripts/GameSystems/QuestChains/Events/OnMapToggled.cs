using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnMapToggled : OnboardingEvent
    {
        [SerializeField, ToggleButtons("Open", "Close", true), HideLabel]
        private bool open;

        public override string Description => "Triggers when the player either opens or closes the map.";

        public override void Activate()
        {
            base.Activate();
            CameraController.Instance.OnMap += OnMap;
        }

        public override void Deactivate()
        {
            base.Deactivate();
            CameraController.Instance.OnMap -= OnMap;
        }

        private void OnMap(bool value)
        {
            if (value == open)
            {
                TriggerEvent();
            }
        }
    }
}