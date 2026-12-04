using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public class UIScaler : MonoBehaviour
    {
        [SerializeField]
        private PanelSettings _panelSettings;
        private PanelSettings PanelSettings => _panelSettings;

        private void Awake()
        {
            GameInitializer.onLoadingProgress += LoadingProgress;
            GameInitializer.OnLoadingScreenEnd += LoadingScreenEnd;
            UserPrefs.UIScale.ValueChanged += UpdateScale;
        }

        private void LoadingProgress(float v, string _)
        {
            if (Mathf.Approximately(v, 0f))
            {
                UpdateScale(1);
            }
        }

        private void LoadingScreenEnd()
        {
            UpdateScale(UserPrefs.UIScale.Value);
        }

        private void OnDestroy()
        {
            UserPrefs.UIScale.ValueChanged -= UpdateScale;
        }

        private void UpdateScale(float value)
        {
            PanelSettings.scale = value;
        }
    }
}