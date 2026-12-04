using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ConfirmationOverlay : RishElement<ConfirmationOverlayProps>
    {
        protected override Element Render() => VStack.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            gap: 3,
            children: new Children
            {
                Props.content,
                HStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        SmallButton.Create(
                            className: "flex-basis-50",
                            label: !string.IsNullOrEmpty(Props.confirmButtonText) ? Props.confirmButtonText : "Confirm",
                            irreversible: Props.irreversable,
                            disabled: Props.confirmButtonDisabled,
                            action: OnConfirmButtonClicked),
                        SmallButton.Create(
                            className: "flex-basis-50",
                            type: SmallButton.Type.Secondary,
                            label: !string.IsNullOrEmpty(Props.cancelButtonText) ? Props.cancelButtonText : "Cancel",
                            action: OnCancelButtonClicked)
                    })
            });

        private void OnConfirmButtonClicked() => Props.confirmAction?.Invoke();

        private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
    }

    [RishValueType]
    public struct ConfirmationOverlayProps
    {
        [Expand]
        public VisualAttributes attributes;

        public Element content;
        public bool irreversable;
        public bool confirmButtonDisabled;
        public RishString confirmButtonText;
        public RishString cancelButtonText;

        [IgnoreComparison]
        public Action confirmAction;

        [IgnoreComparison]
        public Action cancelAction;
    }
}