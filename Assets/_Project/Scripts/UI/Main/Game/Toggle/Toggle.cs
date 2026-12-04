using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class Toggle : RishElement<ToggleProps>
    {
        public enum State { Normal, Pressed, Disabled }

        protected override Element Render()
        {
            return AbstractButton.Create(
                action: OnAction,
                isDisabled: Props.disabled,
                normal: Content.Create(on: Props.on, state: State.Normal),
                pressed: Content.Create(on: Props.on, state: State.Pressed),
                disabled: Content.Create(on: Props.on, state: State.Disabled));
        }

        private void OnAction() => Props.action?.Invoke(!Props.on);
    }

    [RishValueType]
    public struct ToggleProps
    {
        public bool on;
        public bool disabled;

        [IgnoreComparison]
        public Action<bool> action;
    }
}