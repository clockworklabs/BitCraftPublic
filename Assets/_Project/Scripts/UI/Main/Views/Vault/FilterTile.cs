using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class FilterTile : RishElement<FilterTileProps>
        {
            protected override Element Render()
            {
                return SimpleTooltip.Create(
                    content: Div.Create(
                        className: "vault-filter-tile",
                        children: SmallTile.Create(
                            icon: Props.icon,
                            selected: Props.selected,
                            action: OnClick)),
                    text: Props.tooltipText,
                    showTip: true);
            }

            private void OnClick() => Props.clickAction?.Invoke(Props.index);
        }

        [RishValueType]
        public struct FilterTileProps
        {
            public RishString icon;
            public bool selected;
            public int index;
            public RishString tooltipText;

            [IgnoreComparison]
            public Action<int> clickAction;
        }
    }
}