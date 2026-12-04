using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class TakeoverAlert
    {
        public partial class Content : RishElement<ContentProps>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                PopupEvents.RaiseOpenEvent(PopupType.Takeover);
                Focusable();
                Focus();
            }
            void IMountingListener.ElementWillUnmount()
            {
                PopupEvents.RaiseCloseEvent(PopupType.Takeover);
                Blur();
            }

            protected override Element Render() => Div.Create(
                className: new ClassName
                {
                    "absolute-fill",
                    "bg-wine--80",
                    "justify-content-center",
                    "align-items-center",
                    "pointer-detection"
                },
                children: TooltipsContext.Create(
                    children: DropdownContext.Create(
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
                                                        action: SappyProps.CancelAction)
                                                    : Element.Null
                                            })
                                        : Element.Null
                                })))));
        }

        [RishValueType]
        public struct ContentProps
        {
            public RishString title;

            public Element content;

            public bool showSubmit;
            public RishString submitText;
            public bool showCancel;
            public RishString cancelText;

            public bool irreversible;

            public Action submitAction;
            public Action cancelAction;
        }
    }
}