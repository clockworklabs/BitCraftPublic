using UnityEngine;

namespace BitCraft
{
    public static class FPSCapController
    {
        private static bool IsInTitleScreen { get; set; }
        private static bool IsInLoadingScreen { get; set; }
        private static int Cap { get; set; }

        private static bool Focused { get; set; }

        private static bool IsBackgroundModeEnabled { get; set; }


        static FPSCapController()
        {
            GameInitializer.onLoadingProgress += OnLoadingProgress;
            OnLoadingProgress(0, null);

            UserPrefs.MaxFPS.ValueChanged += MaxFPSOnValueChanged;
            BackgroundModeManager.Toggled += BackgroundModeManager_OnToggled;

            MaxFPSOnValueChanged(UserPrefs.MaxFPS);
        }

        // This triggers construction of this static class
        public static void Init() { }

        private static void UpdateTargetFrameRate()
        {
            var frameRate = IsBackgroundModeEnabled ? 30 : IsInTitleScreen ? 60 : IsInLoadingScreen ? 240 : Focused ? Cap : UserPrefs.UnfocusedFPS.Value;
            Application.targetFrameRate = frameRate;
        }

        private static void OnLoadingProgress(float value, string message)
        {
            IsInTitleScreen = value == 0;
            IsInLoadingScreen = value > 0 && value < 1;
            UpdateTargetFrameRate();
        }

        private static void MaxFPSOnValueChanged(int newValue)
        {
            Cap = newValue;
            UpdateTargetFrameRate();
        }

        public static void UpdateFocusState(bool focused)
        {
            Focused = focused;
            UpdateTargetFrameRate();
        }

        private static void BackgroundModeManager_OnToggled(bool isActive)
        {
            IsBackgroundModeEnabled = isActive;
            UpdateTargetFrameRate();
        }
    }
}