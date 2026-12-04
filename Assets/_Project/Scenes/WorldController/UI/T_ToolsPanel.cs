using System;
using System.Linq;
using TMPro;
using UnityEngine;
using Toggle = UnityEngine.UI.Toggle;

namespace BitCraft
{
    public class T_ToolsPanel : MonoBehaviour
    {
        [Header("Tool Selection")]
        public TMP_Dropdown ToolDropdown;
        public TMP_Text PreviewPointCountText;
        public Toggle UsePreviewPointsLODToggle;

        public void OnEnable()
        {
            T_ToolManager.OnToolChanged += OnToolChanged;
            T_SharedPreviewPoints.OnPreviewSetChanged += OnPreviewSetChanged;
            SetupToolDropdown();
        }

        public void OnDisable()
        {
            T_ToolManager.OnToolChanged -= OnToolChanged;
            T_SharedPreviewPoints.OnPreviewSetChanged -= OnPreviewSetChanged;
        }

        private void OnPreviewSetChanged()
        {
            PreviewPointCountText.text = $"{T_SharedPreviewPoints.Instance.Points.Count} points";
        }

        private void OnToolChanged(T_ToolTypeCode toolType)
        {
            ToolDropdown.SetValueWithoutNotify((int)toolType - 1);
        }

        private void SetupToolDropdown()
        {
            if (ToolDropdown == null) return;

            ToolDropdown.ClearOptions();

            var options = Enum.GetNames(typeof(T_ToolTypeCode))
                              .Select(toolType =>
                                  new TMP_Dropdown.OptionData(StringUtils.SplitAtCapitals(toolType)))
                              .ToList();
            ToolDropdown.AddOptions(options);
        }

        public void UpdateToolFromInput()
        {
            var tool = (T_ToolTypeCode)(ToolDropdown.value + 1);
            T_ToolManager.Instance.SetToolType(tool);
        }

        public void ClearPoints()
        {
            T_SharedPreviewPoints.Instance.Clear();
        }

        public void UpdateUsePointLODFromInput()
        {
            T_PreviewPointsRenderer.Instance.SetUseScreenspaceLOD(UsePreviewPointsLODToggle.isOn);
        }
    }
}