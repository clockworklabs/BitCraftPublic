using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class HeroNotifications
    {
        public partial class Notification : RishElement<BannerProps>, IMountingListener, ICustomUnmountListener
        {
            private CountdownId TimerId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                PopupEvents.RaiseOpenEvent(PopupType.HeroNotification);

                TimerId.Stop();
                TimerId = DoMotion.Countdown(5, Sappy.OnExpiration);
            }
            void IMountingListener.ElementWillUnmount()
            {
                TimerId.Stop();
            }

            void ICustomUnmountListener.UnmountRequested()
            {
                TimerId.Stop();

                PopupEvents.RaiseCloseEvent(PopupType.HeroNotification);
                CanUnmount();
            }
            void ICustomUnmountListener.Unmounted() { }

            protected override Element Render()
            {
                var fastTween = new Tween { duration = 0.35f, ease = Ease.Back };
                return Div.Create(
                    className: new ClassName
                    {
                        "hero-notification",
                        "position-absolute",
                        "mt-n3",
                        "left-50",
                        "translate-x"
                    }, children: new Children
                    {
                        MotionDiv.Create(
                            key: 1,
                            className: "absolute-fill",
                            initial: new Initial {
                                opacity = 0,
                                translate = new Translate(0, -240)
                            },
                            animate: new Target {
                                opacity = 1,
                                translate = new Translate(0, 0),
                                transition = new Transition
                                {
                                    opacity = fastTween
                                }
                            },
                            exit: new Target {
                                opacity = 0,
                                translate = new Translate(0, -240),
                                transition = new Transition
                                {
                                    opacity = fastTween
                                }
                            },
                            children: Image.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "align-items-center"
                                },
                                spriteAddress: "UI/notification-hero-background",
                                children: VStack.Create(
                                    className: new ClassName
                                    {
                                        "pt-3",
                                        "align-items-center",
                                        "text-paper",
                                        "text-center"
                                    },
                                    gap: 3,
                                    children: new Children
                                    {
                                        Props.icon.IsEmpty ? Element.Null : Icon.Create(size: 4, symbol: Props.icon),
                                        H5.Create(text: Props.title),
                                        H3.Create(text: Props.text)
                                    }))),
                        MotionDiv.Create(
                            key: 2,
                            className: new ClassName
                            {
                                "absolute-fill",
                                "align-items-center"
                            },
                            initial: new Initial { opacity = 0 },
                            animate: new Target
                            {
                                opacity = 1,
                                transition = new Transition(Tween.Default)
                                {
                                    delay = 0.25f
                                }
                            },
                            exit: new Target {
                                opacity = 0,
                                transition = new Transition(fastTween)
                            },
                            children: CloseButton.Create(iconOverride: BasicIcons.ArrowUp, action: Sappy.OnDismiss))
                    });
            }

            [SapTarget]
            private void OnExpiration() => Props.onExpiration?.Invoke();
            [SapTarget]
            private void OnDismiss() => Props.onDismiss?.Invoke();
        }

        [RishValueType]
        public struct BannerProps
        {
            public RishString icon;
            public RishString title;
            public RishString text;

            [IgnoreComparison]
            public Action onExpiration;
            [IgnoreComparison]
            public Action onDismiss;
        }
    }
}