using System;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class EmblemEditorModal
    {
        private partial class Option : RishElement<OptionProps>
        {
            protected override Element Render() => SmallTile.Create(
                icon: Props.iconAddress,
                iconColor: Props.iconColor,
                selected: Props.selected,
                action: OnSelected);

            private void OnSelected() => Props.selectedAction?.Invoke(Props.id);
        }

        [RishValueType]
        public struct OptionProps
        {
            public int id;
            public RishString iconAddress;
            public Color? iconColor;
            public bool selected;

            [IgnoreComparison]
            public Action<int> selectedAction;
        }
    }
}