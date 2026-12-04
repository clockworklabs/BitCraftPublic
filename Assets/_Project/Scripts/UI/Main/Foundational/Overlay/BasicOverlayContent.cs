using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class OverlayContext
    {
        public partial class BasicOverlayContent : RishElement<BasicOverlayContentProps>
        {
            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "bg-wine--80",
                    "justify-content-center",
                    "align-items-center",
                    "pointer-detection"
                },
                children: ComplexContainer.Create(
                    className: new ClassName
                    {
                        "takeover",
                        "p-5",
                        "themed",
                        "text-azure"
                    },
                    context: UIContext.HUD,
                    borderDetails: 4,
                    content: VStack.Create(
                        gap: 4,
                        children: new Children
                        {
                            Props.title.IsEmpty
                                ? Element.Null
                                : new Children
                                {
                                    H5.Create(className: "text-center", text: Props.title, enableRichText: true),
                                    RTL.Create(size: RTL.Size.S600, details: 4)
                                },
                            Props.content,
                            Props.showSubmit || Props.showCancel
                                ? HStack.Create(
                                    className: "justify-content-center",
                                    gap: 1,
                                    children: new Children
                                    {
                                        Props.showSubmit
                                            ? SmallButton.Create(
                                                className: "flex-basis-50",
                                                label: Props.submitText.IsEmpty ? "Yes" : Props.submitText,
                                                irreversible: Props.irreversible,
                                                action: SappyProps.SubmitAction)
                                            : Element.Null,
                                        Props.showCancel
                                            ? SmallButton.Create(
                                                className: "flex-basis-50",
                                                label: Props.cancelText.IsEmpty ? "Cancel" : Props.cancelText,
                                                type: SmallButton.Type.Secondary,
                                                action: Sappy.Cancel)
                                            : Element.Null
                                    })
                                : Element.Null
                        })));

            [SapTarget]
            private void Cancel() => GetFirstAncestorOfType<OverlayContext>()?.PopOverlay();
        }
        
        [RishValueType]
        public struct BasicOverlayContentProps
        {
            public RishString title;
            public Element content;
            public bool showSubmit;
            public bool showCancel;
            public RishString submitText;
            public RishString cancelText;
            public Action submitAction;
            public bool irreversible;
        }
    }
}