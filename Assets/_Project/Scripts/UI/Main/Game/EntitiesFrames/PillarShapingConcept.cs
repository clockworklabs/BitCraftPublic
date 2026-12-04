using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PillarShapingConcept : RishElement<PillarShapingConceptProps>
    {
        protected override Element Render()
        {
            var PillarShaping = PillarShapingDesc.Get(Props.id);

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                tier: PillarShaping.Tier,
                /*rarity: PillarShaping.Rarity, */
                iconSpriteAddress: PillarShaping.IconAddress,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: OnAction);

            return PillarShapingTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor,
                playerBased: Props.playerBasedTooltip);
        }

        private void OnAction() => Props.action?.Invoke();
    }

    [RishValueType]
    public struct PillarShapingConceptProps
    {
        public int id;
        public bool isNew;
        public bool selectable;
        public bool selected;

        public ButtonType buttonType;

        public TooltipAnchor? tooltipAnchor;
        public bool? playerBasedTooltip;

        [IgnoreComparison]
        public Action action;
    }
}