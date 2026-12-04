using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PavingConcept : RishElement<PavingConceptProps>
    {
        protected override Element Render()
        {
            var paving = PavingTileDesc.Get(Props.id);

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                disabled: Props.disabled,
                tier: paving.Tier,
                /*rarity: paving.Rarity, */
                rarity: Rarity.Basic(),
                iconSpriteAddress: paving.IconAddress,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: OnAction);

            return PavingTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor);
        }

        private void OnAction() => Props.action?.Invoke();
    }

    [RishValueType]
    public struct PavingConceptProps
    {
        public int id;
        public bool disabled;
        public bool isNew;
        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;

        [IgnoreComparison]
        public Action action;
    }
}