using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class PermissionListItem : RishElement<PermissionListItemProps>
        {
            protected override Element Render() => HStack.Create(
                className: "align-items-center",
                gap: 2,
                children: new Children
                {
                    Toggle.Create(
                        on: Props.isOn,
                        disabled: !Props.isEditable,
                        action: OnToggleClicked),
                    P.Create(text: Props.text)
                });

            private void OnToggleClicked(bool value) => Props.toggleAction?.Invoke(Props.index, value);
        }

        [RishValueType]
        public struct PermissionListItemProps
        {
            public int index;
            public bool isOn;
            public RishString text;
            public bool isEditable;

            [IgnoreComparison]
            public Action<int, bool> toggleAction;
        }
    }
}