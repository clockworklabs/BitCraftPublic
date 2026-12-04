using System;
using BitCraft.UI.Randy;
using RishUI;

namespace BitCraft.UI
{
    public partial class InteractableOutlineContainer : RishElement<InteractableOutlineContainerProps>
    {
        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            isDisabled: Props.disabled,
            normal: Content.Create(
                visualState: Props.defaultVisualState ?? VisualState.Normal,
                attributes: Props.attributes,
                content: Props.content),
            hovered: Content.Create(
                visualState: VisualState.Hovered,
                attributes: Props.attributes,
                content: Props.content),
            pressed: Content.Create(
                visualState: VisualState.Pressed,
                attributes: Props.attributes,
                content: Props.content),
            disabled: Content.Create(
                visualState: VisualState.Disabled,
                attributes: Props.attributes,
                content: Props.content));
    }

    [RishValueType]
    public struct InteractableOutlineContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        public InteractableOutlineContainer.VisualState? defaultVisualState;

        public bool disabled;
        public Element content;

        public Action action;
    }
}