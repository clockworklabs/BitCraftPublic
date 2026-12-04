using System;
using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class AbstractDropdown
    {
        public partial class Option : RishElement<OptionProps>
        {
            public enum InputState { Normal, Hovered, Pressed, Disabled }

            protected override Element Render() => AbstractButton.Create(
                action: OnAction,
                isDisabled: Props.option.disabled,
                normal: OptionContent.Create(option: Props.option, state: Props.selected ? InputState.Pressed : InputState.Normal, ellipsisPosition: Props.ellipsisPosition),
                hovered: OptionContent.Create(option: Props.option, state: InputState.Hovered, ellipsisPosition: Props.ellipsisPosition),
                pressed: OptionContent.Create(option: Props.option, state: InputState.Pressed, ellipsisPosition: Props.ellipsisPosition));

            private void OnAction()
            {
                var index = Props.option.index;
                if (!index.HasValue) return;

                Props.action?.Invoke(index.Value);
            }
        }

        [RishValueType]
        public struct OptionProps
        {
            public bool selected;
            public DropdownOption option;
            public TextOverflowPosition ellipsisPosition;

            [IgnoreComparison]
            public Action<int> action;
        }
    }
}