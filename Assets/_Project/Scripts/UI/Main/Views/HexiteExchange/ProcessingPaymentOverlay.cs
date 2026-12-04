using System;
using BitCraft.Multiplatform;
using RishUI;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class ProcessingPaymentOverlay : RishElement<ProcessingPaymentOverlayProps>, IMountingListener, IPropsListener
        {
            public enum Status
            {
                InProgress,
                Cancelled,
                Completed,
                Error,
                OverlayDisabled
            }

            public ProcessingPaymentOverlay()
            {
                RegisterCallback<KeyDownEvent>(OnKeyDown);
            }

            void IMountingListener.ElementDidMount()
            {
                Focusable();
                Focus();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Blur();
            }

            void IPropsListener.PropsDidChange()
            {
                if (Props.status is Status.Cancelled or Status.Completed)
                {
                    Timer.SetTimeout(3f, SappyProps.HideAction);
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: "align-items-center",
                gap: 3,
                children: new Children
                {
                    Props.status switch
                    {
                        Status.InProgress => new Children
                        {
                            H5.Create(text: "Opening Steam overlay"),
                            LoadingSpinner.Create(),
                            P.Create(text: "If this takes a long time, make sure it's enabled in <a href=https://help.steampowered.com/faqs/view/3978-072C-18DF-FBF9><style=link>Steam</style></a>", enableRichText: true),
                            // Steam overlay misplaces clicks on non-main displays on macOS
                            Multi.Platform == Platform.Mac ? P.Create(text: "Can't click in the overlay? Move the game to your main display.") : default
                        },
                        Status.Cancelled => new Children
                        {
                            H5.Create(text: "Payment cancelled"),
                            Icon.Create(size: 6, symbol: BasicIcons.Cross)
                        },
                        Status.Completed => new Children
                        {
                            H5.Create(text: "Payment completed"),
                            Icon.Create(size: 6, symbol: BasicIcons.Check)
                        },
                        Status.Error => new Children
                        {
                            H5.Create(text: "Payment failed"),
                            P.Create(text: "We may be experiencing some technical difficulty, please try again later."),
                            LargeButton.Create(label: "Ok", action: SappyProps.HideAction)
                        },
                        Status.OverlayDisabled => new Children
                        {
                            H5.Create(text: "Steam overlay required"),
                            P.Create(text: "Purchases need the Steam overlay. Enable it in <a href=https://help.steampowered.com/faqs/view/3978-072C-18DF-FBF9><style=link>Steam</style></a>, you may need to restart the game.", enableRichText: true),
                            LargeButton.Create(label: "Ok", action: SappyProps.HideAction)
                        }
                    }
                });
            
            private void OnKeyDown(KeyDownEvent evt)
            {
                if (evt.keyCode != KeyCode.Escape || Props.status is not (Status.Error or Status.OverlayDisabled)) return;
                
                HideAction();
            }
        }

        [RishValueType]
        public struct ProcessingPaymentOverlayProps
        {
            public ProcessingPaymentOverlay.Status status;
            public Action hideAction;
        }
    }
}