using System;
using BitCraft.UI.Randy;
using RishUI;
using RishUI.Events;

namespace BitCraft
{
    public partial class ConstructionWorkButton : RishElement<ConstructionWorkButtonProps>
    {
        public ConstructionWorkButton()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart);
            RegisterCallback<HoverEndEvent>(OnHoverEnd);
        }

        protected override Element Render() => LargeButton.Create(
            className: "align-self-center",
            type: Props.buildInProgress ? LargeButton.Type.Secondary : LargeButton.Type.Primary,
            disabled: Props.disabled,
            action: OnAction,
            label: Props.buildInProgress ? "Stop" : "Build");

        private void OnAction() => Props.action?.Invoke();

        private void OnHoverStart(HoverStartEvent evt) => Props.onHovered?.Invoke(true);
        private void OnHoverEnd(HoverEndEvent evt) => Props.onHovered?.Invoke(false);
    }

    [RishValueType]
    public struct ConstructionWorkButtonProps
    {
        public bool disabled;
        public bool buildInProgress;
        [IgnoreComparison]
        public Action action;
        [IgnoreComparison]
        public Action<bool> onHovered;
    }
}