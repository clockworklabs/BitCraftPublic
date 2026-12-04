using System;
using System.Linq;
using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class ShowControlsUI : AtomicAction
    {
        public enum ControlUIType
        {
            CameraRotation,
            CameraZoom,
            CameraReset,
            ClickToMove,
            HoldToMove,
            Sprint
        }

        public static event Action<bool, ControlUIType> OnShowControlUIExecuted;

        [SerializeField, ToggleButtons("Show", "Hide", true), HideLabel, HorizontalGroup]
        private bool show;

        [SerializeField, HideLabel, HorizontalGroup]
        private ControlUIType controlUI;

        public override string Description =>
            "Displays a UI popup for a explaining a particular control that the player can use, such as showing WASD for camera rotation.";

        public override void Execute()
        {
            // Dont do onboarding for hold-to-move in WASD mode.
            if (SettingsContent.KeybindingsScreen.MostRecentlySetScheme ==
                SettingsContent.ControlSchemeOverlay.ControlScheme.WASD &&
                controlUI == ControlUIType.HoldToMove)
            {
                Done();
                return;
            }

            OnShowControlUIExecuted?.Invoke(show, controlUI);
            Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
        }

        public static void ForceShowControlsUI(ControlUIType type, bool enabled)
        {
            OnShowControlUIExecuted?.Invoke(enabled, type);
        }

        public static void HideAllControlsUI()
        {
            foreach (var uiType in Enum.GetValues(typeof(ControlUIType)).Cast<ControlUIType>())
            {
                ForceShowControlsUI(uiType, false);
            }
        }
    }
}