using System;
using BitCraft.UI.Randy;
using RishUI;

namespace BitCraft.UI
{
    public partial class InteractableSimpleContainer : RishElement<InteractableSimpleContainerProps>
    {
        public enum Type { Outline, Fill }

        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            isDisabled: Props.disabled,
            normal: Content.Create(
                inputState: Props.highlighted ? InputState.Highlighted : InputState.Normal,
                attributes: Props.attributes,
                type: Props.type,
                content: Props.content),
            hovered: Content.Create(
                inputState: InputState.Hovered,
                attributes: Props.attributes,
                type: Props.type,
                content: Props.content),
            pressed: Content.Create(
                inputState: InputState.Pressed,
                attributes: Props.attributes,
                type: Props.type,
                content: Props.content),
            disabled: Content.Create(
                inputState: InputState.Disabled,
                attributes: Props.attributes,
                type: Props.type,
                content: Props.content));
    }

    [RishValueType]
    public struct InteractableSimpleContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        public InteractableSimpleContainer.Type type;
        public bool highlighted;
        public bool disabled;
        public Element content;

        [IgnoreComparison]
        public Action action;
    }
}