using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PavingInstance : RishElement<PavingInstanceProps>
    {
        protected override Element Render()
        {
            var paving = PavingTileDesc.Get(Props.id);

            var frame = EntityFrame.Create(
                size: EntityFrame.Size.Medium,
                quantity: Props.quantity,
                disabled: Props.disabled || Props.quantity <= 0,
                tier: paving.Tier,
                /*rarity: paving.Rarity, */
                rarity: Rarity.Basic(),
                iconSpriteAddress: paving.IconAddress,
                isNew: Props.isNew,
                selectable: Props.selectable,
                selected: Props.selected,
                buttonType: Props.buttonType,
                action: SappyProps.Action);

            return PavingTooltip.Create(
                id: Props.id,
                content: frame,
                anchor: Props.tooltipAnchor);
        }
    }

    [RishValueType]
    public struct PavingInstanceProps
    {
        public int id;
        public int quantity;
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