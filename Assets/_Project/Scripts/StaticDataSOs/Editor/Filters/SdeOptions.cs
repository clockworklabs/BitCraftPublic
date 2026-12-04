#if ODIN_INSPECTOR
using System;
using Sirenix.OdinInspector;
using UnityEditor;

namespace BitCraft.StaticData
{
    [Serializable]
    public class SdeOptions
    {
        [OnValueChanged(nameof(PrefsChanged))]
        public bool autoLoadInBackground;

        [LabelText("Loading Budget (ms per Update)"), MinValue(1), MaxValue(50)]
        [OnValueChanged(nameof(PrefsChanged))]
        public int loadingBudgetMilliseconds;

        private const string PrefAutoLoad = "SDE_AutoLoad";
        private const string PrefLoadBudgetMilliseconds = "SDE_LoadBudgetMilliseconds";
        private bool LoadingPaused => TableInspectorLoader.Paused;

        public static bool AutoLoad => EditorPrefs.GetBool(PrefAutoLoad, false);
        public static int LoadBudgetMilliseconds => Math.Clamp(EditorPrefs.GetInt(PrefLoadBudgetMilliseconds, 8), 1, 50);

        [OnInspectorInit]
        private void Init()
        {
            autoLoadInBackground = AutoLoad;
            loadingBudgetMilliseconds = LoadBudgetMilliseconds;
        }

        private void PrefsChanged()
        {
            EditorPrefs.SetBool(PrefAutoLoad, autoLoadInBackground);
            loadingBudgetMilliseconds = Math.Clamp(loadingBudgetMilliseconds, 1, 50);
            EditorPrefs.SetInt(PrefLoadBudgetMilliseconds, loadingBudgetMilliseconds);
        }

        [HideIf(nameof(LoadingPaused)), Button(ButtonSizes.Large)]
        private void PauseLoading()
        {
            TableInspectorLoader.Paused = true;
        }

        [ShowIf(nameof(LoadingPaused)), Button(ButtonSizes.Large)]
        private void ResumeLoading()
        {
            TableInspectorLoader.Paused = false;
        }
    }
}
#endif
