using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    /// <summary>
    /// UI Panel for the Noise Area Tool.
    /// Coverage settings are managed via the Inspector (Odin) or ScriptableObject asset.
    /// This panel only provides mode switching and action buttons.
    /// </summary>
    public class T_NoiseAreaToolPanel : T_Panel
    {
        [Header("Tool Reference")]
        public T_NoiseAreaTool NoiseAreaTool;

        [Header("Distribution Mode")]
        public TMP_Dropdown DistributionModeDropdown;

        [Header("Noise Settings")]
        public TMP_Dropdown DistributionTypeDropdown;
        public T_SliderInput DistributionAmountSlider;
        public Toggle LocalNoiseToggle;
        public Toggle StrictCountToggle;
        public GameObject NoiseSettingsContainer;

        [Header("Coverage Mode")]
        [Tooltip("Container shown when in Coverage mode (can contain action buttons)")]
        public GameObject CoverageSettingsContainer;

        [Tooltip("Toggle to swap between generated coverage and live DB empire data")]
        public Toggle ShowExistingEmpiresToggle;

        public void OnEnable()
        {
            T_NoiseAreaTool.OnPlacementCountUpdated += OnPlacementCountUpdated;
            T_NoiseAreaTool.OnPlacementCountModeUpdated += OnPlacementCountModeUpdated;
            T_NoiseAreaTool.OnDistributionModeChanged += OnDistributionModeChanged;
            T_NoiseAreaTool.OnCoverageRegenerated += ResetShowExistingEmpiresToggle;
            T_ToolManager.OnToolChanged += OnToolChanged;
            SyncUIFromTool();
        }

        public void OnDisable()
        {
            T_NoiseAreaTool.OnPlacementCountUpdated -= OnPlacementCountUpdated;
            T_NoiseAreaTool.OnPlacementCountModeUpdated -= OnPlacementCountModeUpdated;
            T_NoiseAreaTool.OnDistributionModeChanged -= OnDistributionModeChanged;
            T_NoiseAreaTool.OnCoverageRegenerated -= ResetShowExistingEmpiresToggle;
            T_ToolManager.OnToolChanged -= OnToolChanged;
        }

        private void OnDistributionModeChanged(T_NoiseAreaTool.DistributionMode prevVal, T_NoiseAreaTool.DistributionMode newVal)
        {
            if (DistributionModeDropdown != null)
                DistributionModeDropdown.SetValueWithoutNotify((int)newVal);

            UpdateSettingsContainerVisibility();
        }

        private void OnToolChanged(T_ToolTypeCode newVal)
        {
            SetVisible(newVal == T_ToolTypeCode.NoiseArea);
        }

        /// <summary>
        /// Populates a TMP_Dropdown with enum values, using nice display names.
        /// </summary>
        private void PopulateDropdownFromEnum<T>(TMP_Dropdown dropdown, T currentValue) where T : Enum
        {
            if (dropdown == null) return;

            dropdown.ClearOptions();
            var options = Enum.GetNames(typeof(T))
                .Select(name => Regex.Replace(name, "([a-z])([A-Z])", "$1 $2"))
                .ToList();
            dropdown.AddOptions(options);
            dropdown.SetValueWithoutNotify(Convert.ToInt32(currentValue));
        }

        private void SyncUIFromTool()
        {
            if (NoiseAreaTool == null) return;

            // Populate dropdowns from enums
            PopulateDropdownFromEnum(DistributionModeDropdown, NoiseAreaTool.Distribution);
            PopulateDropdownFromEnum(DistributionTypeDropdown, NoiseAreaTool.PlacementCountMode);

            UpdateSettingsContainerVisibility();
        }

        private void UpdateSettingsContainerVisibility()
        {
            var isCoverageMode = NoiseAreaTool != null && NoiseAreaTool.Distribution == T_NoiseAreaTool.DistributionMode.Coverage;

            if (NoiseSettingsContainer != null)
                NoiseSettingsContainer.SetActive(!isCoverageMode);
            if (CoverageSettingsContainer != null)
                CoverageSettingsContainer.SetActive(isCoverageMode);
        }

        private void OnPlacementCountModeUpdated(T_NoiseAreaTool.CountMode prevVal, T_NoiseAreaTool.CountMode newVal)
        {
            DistributionTypeDropdown.SetValueWithoutNotify((int)newVal);

            switch (NoiseAreaTool.PlacementCountMode)
            {
                case T_NoiseAreaTool.CountMode.ByDensity:
                    {
                        DistributionAmountSlider.Slider.minValue = 0;
                        DistributionAmountSlider.Slider.maxValue = 100_000;
                        DistributionAmountSlider.Slider.SetValueWithoutNotify((int)NoiseAreaTool.DensityPerKm2);
                        break;
                    }
                case T_NoiseAreaTool.CountMode.FixedTotal:
                    {
                        DistributionAmountSlider.Slider.minValue = 1;
                        DistributionAmountSlider.Slider.maxValue = 50_000;
                        DistributionAmountSlider.Slider.SetValueWithoutNotify(NoiseAreaTool.FixedTotalCount);
                        break;
                    }
            }
        }

        private void OnPlacementCountUpdated(int prevVal, int newVal)
        {
            DistributionAmountSlider.Slider.SetValueWithoutNotify(newVal);
        }

        // ============ Noise Mode Hooks ============

        public void UpdateDistributionTypeFromInput()
        {
            NoiseAreaTool.SetPlacementCountMode((T_NoiseAreaTool.CountMode)DistributionTypeDropdown.value);
        }

        public void UpdateDistributionAmountFromInput()
        {
            NoiseAreaTool.SetPlacementAmount((int)DistributionAmountSlider.Slider.value);
        }

        public void UpdateLocalNoiseFromInput()
        {
            NoiseAreaTool.SetLocalNoise(LocalNoiseToggle.isOn);
        }

        public void UpdateStrictCountFromInput()
        {
            NoiseAreaTool.SetStrictCount(StrictCountToggle.isOn);
        }

        public void RefreshPointsFromInput()
        {
            ResetShowExistingEmpiresToggle();
            NoiseAreaTool.RefreshPoints();
        }

        // ============ Distribution Mode Hook ============

        public void UpdateDistributionModeFromInput()
        {
            if (NoiseAreaTool == null || DistributionModeDropdown == null) return;
            NoiseAreaTool.Distribution = (T_NoiseAreaTool.DistributionMode)DistributionModeDropdown.value;
            UpdateSettingsContainerVisibility();
            NoiseAreaTool.RefreshPoints();
        }

        // ============ Coverage Mode Action Hooks ============

        public void DetectLandHook()
        {
            if (NoiseAreaTool == null) return;
            NoiseAreaTool.DetectCoverageLandChunks();
        }

        public void DetectExistingBuildingsHook()
        {
            if (NoiseAreaTool == null) return;
            NoiseAreaTool.DetectCoverageExistingBuildings();
        }

        public void UpdateGameEmpireRendererFromInput()
        {
            if (NoiseAreaTool == null) return;
            NoiseAreaTool.UpdateGameEmpireRenderer();
        }

        public void ShowExistingEmpiresFromInput()
        {
            if (NoiseAreaTool == null) return;

            if (ShowExistingEmpiresToggle != null && !ShowExistingEmpiresToggle.isOn)
            {
                // Toggle was turned off: restore generated data
                NoiseAreaTool.RestoreGeneratedCoverageIfNeeded();
                return;
            }

            NoiseAreaTool.ShowExistingEmpires();
        }

        /// <summary>
        /// Reset the toggle when generated coverage replaces the DB view.
        /// Call this from T_NoiseAreaTool after generation completes.
        /// </summary>
        public void ResetShowExistingEmpiresToggle()
        {
            if (ShowExistingEmpiresToggle != null)
                ShowExistingEmpiresToggle.SetIsOnWithoutNotify(false);
        }
    }
}