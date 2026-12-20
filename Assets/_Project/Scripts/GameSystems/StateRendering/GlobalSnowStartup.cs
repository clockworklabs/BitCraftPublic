using UnityEngine;
using UnityEngine.SceneManagement;

namespace BitCraft
{
    /// <summary>Enable winter visuals when the game scene starts, including editor Play mode.</summary>
    internal static class GlobalSnowStartup
    {
        /// <summary>
        /// Master switch for seasonal weather, read once at startup from <c>winterStage</c> in the client config. When false, no weather
        /// object is created and its graphics settings are hidden, so the game renders and behaves exactly as it does
        /// without this feature.
        /// </summary>
        public static bool SeasonalWeatherAvailable { get; private set; }

        private static GlobalSnowController.WinterStage winterStage;
        private static GlobalSnowController controller;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            // Unsubscribe first so repeated Play sessions also work with domain reload disabled.
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            UserPrefs.SeasonalWeatherEffects.ValueChanged -= OnWeatherChanged;
            UserPrefs.SeasonalWeatherEffects.ValueChanged += OnWeatherChanged;
            controller = null;
            // GameInitializer.Awake has loaded the config by now. Stages are 1-based there so that a missing key (0) means off.
            var configured = Config.WinterStage;
            winterStage = (GlobalSnowController.WinterStage)(configured - 1);
            SeasonalWeatherAvailable = System.Enum.IsDefined(typeof(GlobalSnowController.WinterStage), winterStage);
            if (configured != 0 && !SeasonalWeatherAvailable)
                Debug.LogWarning($"Invalid winterStage {configured} in {Config.ConfigFile}; expected 0 to 3. Winter weather is off.");
            for (var i = 0; i < SceneManager.sceneCount; i++)
                EnsureSnow(SceneManager.GetSceneAt(i));
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => EnsureSnow(scene);

        private static void OnWeatherChanged(UserPrefs.SeasonalWeatherOption option)
        {
            if (controller == null) return;
            controller.geometrySnow = option == UserPrefs.SeasonalWeatherOption.Enhanced;
            controller.enabled = SeasonalWeatherAvailable && option != UserPrefs.SeasonalWeatherOption.Disabled;
        }

        private static void ApplySettings()
        {
            if (SeasonalWeatherAvailable) controller.winterStage = winterStage;
            OnWeatherChanged(UserPrefs.SeasonalWeatherEffects);
        }

        private static void EnsureSnow(Scene scene)
        {
            if (!scene.isLoaded || scene.name != "Main") return;
            // Include disabled instances, since the saved preference may have winter off.
            foreach (var root in scene.GetRootGameObjects())
            {
                var existing = root.GetComponentInChildren<GlobalSnowController>(true);
                if (existing == null) continue;
                controller = existing;
                ApplySettings();
                return;
            }
            if (!SeasonalWeatherAvailable) return;
            var prefab = Resources.Load<GameObject>("GlobalSnow");
            if (prefab == null)
            {
                Debug.LogError("GlobalSnow startup prefab is missing from Resources/GlobalSnow.");
                return;
            }
            var snow = Object.Instantiate(prefab);
            snow.name = "GlobalSnow";
            SceneManager.MoveGameObjectToScene(snow, scene);
            controller = snow.GetComponent<GlobalSnowController>();
            ApplySettings();
        }
    }
}