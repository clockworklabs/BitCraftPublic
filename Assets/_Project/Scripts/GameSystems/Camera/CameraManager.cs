using System;
using UnityEngine;
using UnityEngine.Events;

namespace BitCraft
{
    public class CameraManager : MonoBehaviour
    {
        public enum C_CameraMode
        {
            Game = 1,
            // Cinematic = 2,
            Screenshot = 3,
            Flyover = 4,
        }

        public static C_CameraMode Mode = C_CameraMode.Game;
        public static bool InGame => Mode == C_CameraMode.Game;
        public static bool MovingPlayer => Mode == C_CameraMode.Flyover;
        public static bool DisplayPlayerChat => InGame || Mode == C_CameraMode.Flyover;
        public static bool DisableMap => !InGame;

        public static void SetCameraMode(C_CameraMode mode)
        {
            Instance.SetCameraMode_Instance(mode);
        }

        public void SetCameraMode_Instance(C_CameraMode mode)
        {
            var prevMode = Mode;
            Mode = mode;

            ToggleCameraController(InGame);
            TogglePlayerControls(InGame);
            DisableMapIfVisible(DisableMap);
            OnCameraModeChanged?.Invoke(prevMode, mode);

            StateDrivenCameraAnimator.CrossFade(mode.ToString(), 0f);
        }

        public static CameraManager Instance;
        public Animator StateDrivenCameraAnimator;

        public static event Action<C_CameraMode, C_CameraMode> OnCameraModeChanged;

        public void Awake()
        {
            Instance = this;
        }

        private void ToggleCameraController(bool isOn)
        {
            CameraController.Instance.Gestures.ZoomEnabled = isOn;
            CameraController.Instance.Gestures.PanEnabled = isOn;

            CameraController.Instance.SetActive(isOn);

            if (isOn)
            {
                CameraController.Instance.CutToWorld();
            }
        }

        private void TogglePlayerControls(bool isOn)
        {
            PlayerActionController.Shared.ActionsAllowed = isOn;
            PlayerActionController.Shared.HandlingInput = isOn;
        }

        private void DisableMapIfVisible(bool disableMap)
        {
            if (disableMap &&
                CameraController.Instance.ShowingMap)
            {
                CameraController.Instance.ToggleMap();
            }
        }
    }
}