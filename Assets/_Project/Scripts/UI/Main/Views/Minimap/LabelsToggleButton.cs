using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class MinimapArea
    {
        private partial class LabelsToggleButton : RishElement<NoProps, LabelsToggleButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                WorldspaceTooltipInput.OnActiveChanged += SappyState.SetActive;
            }
            void IMountingListener.ElementWillUnmount()
            {
                WorldspaceTooltipInput.OnActiveChanged -= SappyState.SetActive;
            }
            
            protected override Element Render() => Button.Create(
                tooltip: "Toggle World Labels",
                action: Sappy.Toggle,
                icon: BasicIcons.Tag,
                active: State.active,
                tooltipAnchor: TooltipAnchor.RightMiddle);

            [SapTarget]
            private void Toggle() => WorldspaceTooltipInput.Toggle();
        }

        [RishValueType]
        public struct LabelsToggleButtonState
        {
            public bool active;
        }
    }
}