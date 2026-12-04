using UnityEngine.UI;

namespace BitCraft
{
    public class T_BrushToolPanel : T_Panel
    {
        public Slider BrushRadiusSlider;

        public T_BrushPaintTool BrushTool;

        public void OnEnable()
        {
            T_BrushPaintTool.OnBrushRadiusUpdated += OnBrushRadiusUpdated;
            T_ToolManager.OnToolChanged += OnToolChanged;
        }

        public void OnDisable()
        {
            T_BrushPaintTool.OnBrushRadiusUpdated -= OnBrushRadiusUpdated;
            T_ToolManager.OnToolChanged -= OnToolChanged;
        }

        private void OnToolChanged(T_ToolTypeCode newVal)
        {
            SetVisible(newVal == T_ToolTypeCode.Paint);
        }

        private void OnBrushRadiusUpdated(float oldVal, float newVal)
        {
            BrushRadiusSlider.SetValueWithoutNotify(newVal);
        }

        public void UpdateBrushRadiusFromInput()
        {
            BrushTool.SetBrushRadius((int)BrushRadiusSlider.value);
        }
    }
}