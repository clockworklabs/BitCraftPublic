using System;
using BitCraft.UI.Randy;
using RishUI;

namespace BitCraft.UI
{
    public partial class InteractableComplexContainer : RishElement<InteractableComplexContainerProps>
    {
        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            isDisabled: Props.disabled,
            normal: Content.Create(
                inputState: InputState.Normal,
                attributes: Props.attributes,
                borderDetails: Props.borderDetails,
                contentBehindBorder: Props.contentBehindBorder,
                content: Props.content),
            hovered: Content.Create(
                inputState: InputState.Hovered,
                attributes: Props.attributes,
                borderDetails: Props.borderDetails,
                contentBehindBorder: Props.contentBehindBorder,
                content: Props.content),
            pressed: Content.Create(
                inputState: InputState.Pressed,
                attributes: Props.attributes,
                borderDetails: Props.borderDetails,
                contentBehindBorder: Props.contentBehindBorder,
                content: Props.content),
            disabled: Content.Create(
                inputState: InputState.Disabled,
                attributes: Props.attributes,
                borderDetails: Props.borderDetails,
                contentBehindBorder: Props.contentBehindBorder,
                content: Props.content));
    }

    [RishValueType]
    public struct InteractableComplexContainerProps
    {
        [Expand]
        public VisualAttributes attributes;

        // public bool highlighted;
        public RTLDetails borderDetails;
        public bool disabled;
        public Element contentBehindBorder;
        public Element content;

        public Action action;
    }
}