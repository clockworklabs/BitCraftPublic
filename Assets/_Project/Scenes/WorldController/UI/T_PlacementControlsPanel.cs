using System;
using BitCraft.Codes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_PlacementControlsPanel : MonoBehaviour
    {
        public T_PlacementTypeCode PlacementTypeCode = T_PlacementTypeCode.Resource;
        public static event Action<T_PlacementTypeCode, T_PlacementTypeCode> OnPlacementTypeChanged;
        public T_SliderInput PlacementBatchSizeSlider;

        public TMP_Dropdown PlacementTypeDropdown;

        public void Start()
        {
            UpdatePlacementType(PlacementTypeCode);
            UpdateBatchSizeFromSlider();
            T_NoiseAreaTool.OnDistributionModeChanged += OnDistributionModeChanged;
        }

        private void OnDestroy()
        {
            T_NoiseAreaTool.OnDistributionModeChanged -= OnDistributionModeChanged;
        }

        private void OnDistributionModeChanged(T_NoiseAreaTool.DistributionMode prev, T_NoiseAreaTool.DistributionMode next)
        {
            if (next == T_NoiseAreaTool.DistributionMode.Coverage && PlacementTypeCode != T_PlacementTypeCode.Building)
            {
                UpdatePlacementType(T_PlacementTypeCode.Building);
            }
        }

        public void UpdateBatchSizeFromSlider()
        {
            T_PlacementUtilities.PlacementBatchSize = (int)PlacementBatchSizeSlider.Slider.value;
            // Debug.Log($"Placement batch size {T_PlacementUtilities.PlacementBatchSize}");
        }

        private void UpdatePlacementType(T_PlacementTypeCode placementTypeCode)
        {
            var prev = PlacementTypeCode;
            PlacementTypeCode = placementTypeCode;

            PlacementTypeDropdown.SetValueWithoutNotify((int)placementTypeCode - 1);
            OnPlacementTypeChanged?.Invoke(prev, placementTypeCode);
        }

        public void UpdatePlacementTypeFromInput()
        {
            UpdatePlacementType((T_PlacementTypeCode)(PlacementTypeDropdown.value + 1));
        }
    }
}