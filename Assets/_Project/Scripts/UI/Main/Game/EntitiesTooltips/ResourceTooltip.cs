using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class ResourceTooltip : RishElement<ResourceTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            interactable: true,
            tooltip: Props.id > 0
                ? ResourceInfo.Create(
                    id: Props.id,
                    showHeader: true,
                    showActions: Props.showActions,
                    hideButtons: Props.hideButtons,
                    hideOpenInCompendium: Props.hideOpenInCompendium,
                    primaryAction: Props.primaryAction)
                : Element.Null);
    }

    [RishValueType]
    public struct ResourceTooltipProps
    {
        public int id;
        public Element content;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}