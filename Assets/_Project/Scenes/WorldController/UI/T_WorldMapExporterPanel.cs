using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// Panel for the World Map Exporter scene. Single place for UI hooks and management of capture/export.
    /// Wire Exporter + Export button in inspector; optionally bind path, resolution, layer toggles.
    /// Call SyncExporterToUi() to push exporter state into UI; SyncUiToExporter() runs before export.
    /// </summary>
    public class T_WorldMapExporterPanel : T_ScenePanel
    {
        [Header("Exporter & capture mgmt")]
        public WorldMapExporter Exporter;

        [Header("Export action")]
        public Button ExportButton;

        [Header("Optional UI hooks (sync to Exporter when set)")]
        public TMP_InputField ResolutionInputField;
        public Toggle IncludeBiomesToggle;
        public Toggle IncludeEmpireToggle;
        public Toggle IncludeWatchtowerOutlinesToggle;
        public Toggle IncludeWatchtowersToggle;
        public Toggle ExportLayersSeparatelyToggle;
        public TMP_Dropdown MarkerStyleDropdown;
        public T_SliderInput MarkerSizeSlider;

        [Header("Optional preview (capture only, no file)")]
        public Button PreviewButton;
        public RawImage PreviewImage;

        public override void OnEnable()
        {
            base.OnEnable();
            if (ExportButton != null)
                ExportButton.onClick.AddListener(OnExportClicked);
            if (PreviewButton != null)
                PreviewButton.onClick.AddListener(OnPreviewClicked);
            SyncExporterToUi();
        }

        public override void OnDisable()
        {
            if (ExportButton != null)
                ExportButton.onClick.RemoveListener(OnExportClicked);
            if (PreviewButton != null)
                PreviewButton.onClick.RemoveListener(OnPreviewClicked);
            base.OnDisable();
        }

        /// <summary>Push current Exporter settings into UI so controls reflect state.</summary>
        public void SyncExporterToUi()
        {
            if (Exporter == null) return;
            if (ResolutionInputField != null)
                ResolutionInputField.text = Exporter.Resolution.ToString();
            if (IncludeBiomesToggle != null) IncludeBiomesToggle.isOn = Exporter.IncludeBiomes;
            if (IncludeEmpireToggle != null) IncludeEmpireToggle.isOn = Exporter.IncludeEmpire;
            if (IncludeWatchtowerOutlinesToggle != null) IncludeWatchtowerOutlinesToggle.isOn = Exporter.IncludeWatchtowerOutlines;
            if (IncludeWatchtowersToggle != null) IncludeWatchtowersToggle.isOn = Exporter.IncludeWatchtowers;
            if (ExportLayersSeparatelyToggle != null) ExportLayersSeparatelyToggle.isOn = Exporter.ExportLayersSeparately;
            if (MarkerStyleDropdown != null) MarkerStyleDropdown.SetValueWithoutNotify((int)Exporter.WatchtowerMarkerStyle);
            if (MarkerSizeSlider != null) MarkerSizeSlider.SetValueWithoutNotify(Exporter.WatchtowerMarkerSize);
        }

        private void SyncUiToExporter()
        {
            if (Exporter == null) return;
            if (ResolutionInputField != null && !string.IsNullOrEmpty(ResolutionInputField.text) && int.TryParse(ResolutionInputField.text, out var res))
                Exporter.Resolution = res;
            if (IncludeBiomesToggle != null) Exporter.IncludeBiomes = IncludeBiomesToggle.isOn;
            if (IncludeEmpireToggle != null) Exporter.IncludeEmpire = IncludeEmpireToggle.isOn;
            if (IncludeWatchtowerOutlinesToggle != null) Exporter.IncludeWatchtowerOutlines = IncludeWatchtowerOutlinesToggle.isOn;
            if (IncludeWatchtowersToggle != null) Exporter.IncludeWatchtowers = IncludeWatchtowersToggle.isOn;
            if (ExportLayersSeparatelyToggle != null) Exporter.ExportLayersSeparately = ExportLayersSeparatelyToggle.isOn;
            if (MarkerStyleDropdown != null) Exporter.WatchtowerMarkerStyle = (WatchtowerMarkerStyle)MarkerStyleDropdown.value;
            if (MarkerSizeSlider != null) Exporter.WatchtowerMarkerSize = (int)MarkerSizeSlider.Slider.value;
        }

        private void OnExportClicked()
        {
            SyncUiToExporter();
            if (Exporter == null)
            {
                Debug.LogError("[T_WorldMapExporterPanel] No exporter assigned.");
                return;
            }
            T_LoadingPanel.Instance?.Show();
            Exporter.RequestExport(OnExportStatus);
        }

        private void OnPreviewClicked()
        {
            SyncUiToExporter();
            if (Exporter == null || PreviewImage == null) return;
            T_LoadingPanel.Instance?.Show();
            const int previewRes = 512;
            if (Exporter.CapturePreview(previewRes, out var tex, out var err))
            {
                PreviewImage.texture = tex;
                PreviewImage.enabled = true;
            }
            else if (!string.IsNullOrEmpty(err))
            {
                Debug.LogError($"[T_WorldMapExporterPanel] Preview failed: {err}");
            }
            T_LoadingPanel.Instance?.Hide();
        }

        private void OnExportStatus(string message)
        {
            T_LoadingPanel.Instance?.Hide();
            if (string.IsNullOrEmpty(message)) return;
            if (message.StartsWith("Error:") || message.StartsWith("No ") || message.Contains("failed") || message == "Export failed.")
                Debug.LogError($"[T_WorldMapExporterPanel] {message}");
        }
    }
}
