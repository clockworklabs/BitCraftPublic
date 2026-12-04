using RishUI;

using BitCraft.Spacetime;

namespace BitCraft.UI.Randy
{
    public partial class CreatureTooltip : RishElement<CreatureTooltipProps>
    {
        protected override Element Render() => EntityTooltip.Create(
            anchor: Props.anchor,
            content: Props.content,
            interactable: true,
            tooltip: Props.type != EnemyType.None
                ? CreatureInfo.Create(
                    type: Props.type,
                    showHeader: true,
                    showActions: Props.showActions,
                    primaryAction: Props.primaryAction,
                    hideButtons: Props.hideButtons,
                    hideOpenInCompendium: Props.hideOpenInCompendium)
                : Element.Null);
    }

    [RishValueType]
    public struct CreatureTooltipProps
    {
        public EnemyType type;
        public Element content;
        public bool showActions;
        public bool hideButtons;
        public bool hideOpenInCompendium;
        public RishString primaryAction;

        public TooltipAnchor? anchor;
    }
}