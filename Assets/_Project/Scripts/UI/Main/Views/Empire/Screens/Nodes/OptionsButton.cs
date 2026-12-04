using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class OptionsButton : RishElement<OptionsButtonProps>
        {
            protected override Element Render() => SmallButton.Create(
                type: SmallButton.Type.Secondary,
                icon: BasicIcons.Ellipsis,
                action: OnButtonClicked);

            private void OnButtonClicked() => Props.clickAction?.Invoke(Props.index);
        }

        [RishValueType]
        public struct OptionsButtonProps
        {
            public int index;

            [IgnoreComparison]
            public Action<int> clickAction;
        }
    }
}