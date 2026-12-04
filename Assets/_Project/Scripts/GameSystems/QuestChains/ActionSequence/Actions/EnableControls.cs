using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.Onboarding.New
{
    public class EnableControls : AtomicAction
    {
        private enum ControlType
        {
            CameraZoom,
            CameraPan,
            PlayerActions,
            PlayerActionsAndMovement
        }

        [Serializable]
        private struct Control
        {
            [HorizontalGroup(width: 15), HideLabel]
            public bool enable;

            [HorizontalGroup, HideLabel]
            public ControlType controlType;
        }

        private CameraController Camera => CameraController.Instance;

        public override string Description => "Enables or disables specific controls for the player.";

        [SerializeField]
        private List<Control> controls;

        public override void Execute()
        {
            if (controls != null)
            {
                foreach (var control in controls)
                {
                    switch (control.controlType)
                    {
                        case ControlType.CameraZoom:
                            Camera.Gestures.ZoomEnabled = control.enable;
                            break;

                        case ControlType.CameraPan:
                            Camera.Gestures.PanEnabled = control.enable;
                            break;

                        case ControlType.PlayerActions:
                            PlayerActionController.Shared.ActionsAllowed = control.enable;
                            break;

                        case ControlType.PlayerActionsAndMovement:
                            PlayerActionController.Shared.HandlingInput = control.enable;
                            break;
                    }
                }
            }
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

        public static void EnableAllControls()
        {
            CameraController.Instance.Gestures.ZoomEnabled = true;
            CameraController.Instance.Gestures.PanEnabled = true;
            PlayerActionController.Shared.ActionsAllowed = true;
            PlayerActionController.Shared.HandlingInput = true;
        }
    }
}