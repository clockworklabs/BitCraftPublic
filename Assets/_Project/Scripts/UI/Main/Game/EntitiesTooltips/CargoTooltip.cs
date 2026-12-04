using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CargoTooltip : RishElement<CargoTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            showTip: Props.showTip,
            interactable: true,
            tooltip: Props.id > 0
                ? CargoInfo.Create(
                    id: Props.id,
                    showHeader: true,
                    showActions: Props.showActions,
                    hideButtons: Props.hideButtons,
                    hideOpenInCompendium: Props.hideOpenInCompendium,
                    primaryAction: Props.primaryAction)
                : Element.Null);
    }

    [RishValueType]
    public struct CargoTooltipProps
    {
        public int id;
        public bool? showTip;
        public bool hideOpenInCompendium;
        public Element content;
        public bool showActions;
        public bool hideButtons;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}