using System;
using RishUI;


namespace BitCraft.UI.Randy
{
    public partial class CloseButton : RishElement<CloseButtonProps>
    {
        public enum Color { Paper, Azure }

        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            normal: Content.Create(attributes: Props.attributes, color: Props.color, iconOverride: Props.iconOverride, state: State.Normal),
            hovered: Content.Create(attributes: Props.attributes, color: Props.color, iconOverride: Props.iconOverride, state: State.Hovered),
            pressed: Content.Create(attributes: Props.attributes, color: Props.color, iconOverride: Props.iconOverride, state: State.Pressed));
    }

    [RishValueType]
    public struct CloseButtonProps
    {
        [Expand]
        public VisualAttributes attributes;
        
        public CloseButton.Color color;
        public RishString iconOverride;

        public Action action;
    }
}