using BitCraft.Spacetime;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class ItemTooltip : RishElement<ItemTooltipProps>
    {
        protected override Element Render()
        {
            var comparisonId = -1;
            if (ItemDesc.TryGet(Props.id, out var itemDesc))
            {
                comparisonId = -1;
            }

            // To test
            // comparisonId = 6;

            return EntityTooltip.Create(
                anchor: Props.anchor,
                content: Props.content,
                showTip: Props.showTip,
                interactable: true,
                tooltip: Props.id > 0
                    ? ItemInfo.Create(
                        id: Props.id,
                        showHeader: true,
                        durability: Props.durability,
                        maxDurability: Props.maxDurability,
                        hideButtons: Props.hideButtons,
                        hideOpenInCompendium: Props.hideOpenInCompendium || !itemDesc.CompendiumEntry,
                        showActions: Props.showActions,
                        primaryAction: Props.primaryAction)
                    : Element.Null,
                comparisonTooltip: Props.id > 0 && comparisonId > 0
                    ? ItemInfo.Create(
                        id: comparisonId,
                        showHeader: true,
                        showFrame: true,
                        hideOpenInCompendium: true,
                        durability: Props.durability,
                        maxDurability: Props.maxDurability)
                    : Element.Null);
        }
    }

    [RishValueType]
    public struct ItemTooltipProps
    {
        public int id;
        public bool? showTip;
        public Element content;
        public int? durability;
        public int? maxDurability;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}