using System.Collections.Generic;
using BitCraft.Codes;
using BitCraft.WorldGeneration_4_0.Resources;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_ResourcePlacementPanel : T_Panel
    {
        public ResourceDefinition ResourceDefinition;
        public int PlacementBatchSize => T_PlacementUtilities.PlacementBatchSize;

        public Toggle DryRunToggle;
        public Toggle AddToResourcesLogToggle;
        public Toggle LogPlacementToggle;
        public Toggle IgnoreBiomeToggle;
        public Toggle UseClumpChanceToggle;
        public Slider ClumpChanceMultiplierSlider;
        public GameObject ClumpChanceMultiplierSliderParent;
        public TMP_InputField ClumpChanceMultiplierInputField;
        public TMP_Text SelectedResourceLabelText;

        public void OnEnable()
        {
            UpdateClumpChanceMultiplierFromSliderInput();

            T_WorldController.OnInitialized += T_ResourcePlacement.Init;
            T_PlacementControlsPanel.OnPlacementTypeChanged += OnPlacementTypeChanged;
        }

        public void OnDisable()
        {
            T_WorldController.OnInitialized -= T_ResourcePlacement.Init;
            T_PlacementControlsPanel.OnPlacementTypeChanged -= OnPlacementTypeChanged;
        }

        private void OnPlacementTypeChanged(T_PlacementTypeCode oldVal, T_PlacementTypeCode newVal)
        {
            SetVisible(newVal == T_PlacementTypeCode.Resource);
        }

        public void Update()
        {
            var resourceText = ResourceDefinition?.name ?? "None";
            if (!SelectedResourceLabelText.text.Equals(resourceText))
                SelectedResourceLabelText.text = resourceText;
        }

        public void PlaceResourcesHook()
        {
            if (ResourceDefinition == null)
            {
                Debug.LogError("Missing ResourceDefinition");
                return;
            }

            T_SharedPreviewPoints.Instance.RestoreSource();

            var positions = T_SharedPreviewPoints.Instance.Points;
            if (positions.Count == 0)
            {
                Debug.LogError("No positions found");
                return;
            }

            if (!DryRunToggle.isOn)
            {
                var title = "Confirm Placement";
                var body = $"Place {positions.Count} '{ResourceDefinition.name}' resources? This is NOT a dry run.";

                T_ConfirmModal.Instance.Open(title, body, onConfirm: () => DoPlaceResources(positions));
                return;
            }

            DoPlaceResources(positions);
        }

        private void DoPlaceResources(IReadOnlyCollection<Vector3> positions)
        {
            if (!T_ResourcePlacement.PlaceResourcesFromLocations(
                    ResourceDefinition,
                    T_WorldController.Instance.Biomes,
                    positions,
                    PlacementBatchSize,
                    DryRunToggle.isOn,
                    AddToResourcesLogToggle.isOn,
                    LogPlacementToggle.isOn,
                    IgnoreBiomeToggle.isOn,
                    12345,
                    UseClumpChanceToggle.isOn ? ClumpChanceMultiplierSlider.value : null))
            {
                Debug.LogError("Failed to place resources from locations");
            }
        }

        public void ToggleClampChanceHook()
        {
            ClumpChanceMultiplierSliderParent.SetActive(UseClumpChanceToggle.isOn);
        }

        public void UpdateClumpChanceMultiplierFromSliderInput()
        {
            ClumpChanceMultiplierInputField.text = ClumpChanceMultiplierSlider.value.ToString("0.000");
        }

        public void UpdateClumpChanceMultiplierFromTextInput()
        {
            var val = float.TryParse(ClumpChanceMultiplierInputField.text, out var textVal) ? textVal : 0;
            ClumpChanceMultiplierSlider.SetValueWithoutNotify(val);
        }
    }
}