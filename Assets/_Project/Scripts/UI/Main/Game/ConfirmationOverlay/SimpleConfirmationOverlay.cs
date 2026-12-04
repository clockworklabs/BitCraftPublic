using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SimpleConfirmationOverlay : RishElement<SimpleConfirmationOverlayProps>
    {
        protected override Element Render() => ConfirmationOverlay.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            content: VStack.Create(
                className: new ClassName
                {
                    "text-center",
                    "themed",
                    "text-azure",
                    "p-4"
                },
                gap: 3,
                children: new Children
                {
                    H4.Create(text: Props.title),
                    P.Create(text: Props.text, enableRichText: true)
                }),
            irreversable: Props.irreversable,
            confirmButtonText: Props.confirmButtonText,
            cancelButtonText: Props.cancelButtonText,
            confirmAction: OnConfirmButtonAction,
            cancelAction: OnCancelButtonAction);

        private void OnConfirmButtonAction() => Props.confirmAction?.Invoke();

        private void OnCancelButtonAction() => Props.cancelAction?.Invoke();
    }

    [RishValueType]
    public struct SimpleConfirmationOverlayProps
    {
        [Expand]
        public VisualAttributes attributes;

        public RishString title;
        public RishString text;
        public bool irreversable;
        public RishString confirmButtonText;
        public RishString cancelButtonText;

        [IgnoreComparison]
        public Action confirmAction;

        [IgnoreComparison]
        public Action cancelAction;
    }
}