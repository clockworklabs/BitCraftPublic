using BitCraft.Spacetime;
using RishUI;
using Roots;

using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class BannerNotifications
    {
        public partial class Notification : RishElement<BannerProps>, ICustomUnmountListener, IPropsListener<BannerProps>
        {
            void IPropsListener<BannerProps>.PropsDidChange(BannerProps? prev)
            {
                PopupEvents.RaiseOpenEvent(DeterminePopupType());
            }

            void IPropsListener<BannerProps>.PropsWillChange()
            {
            }

            void ICustomUnmountListener.UnmountRequested()
            {
                PopupEvents.RaiseCloseEvent(DeterminePopupType());
                CanUnmount();
            }
            void ICustomUnmountListener.Unmounted() { }

            private PopupType DeterminePopupType()
            {
                return Props.severity switch
                {
                    NotificationSeverity.Info => PopupType.BannerNotificationInfo,
                    NotificationSeverity.ActionDenied => PopupType.BannerNotificationActionDenied,
                    NotificationSeverity.ReducerError => PopupType.BannerNotificationError,
                    _ => PopupType.BannerNotificationInfo
                };
            }

            protected override Element Render() => MotionDiv.Create(
                className: "absolute-fill",
                initial: new Initial
                {
                    opacity = 0,
                    translate = new Translate(0, 50)
                },
                animate: new Target
                {
                    opacity = 1,
                    translate = new Translate(0, 0)
                },
                exit: new Target
                {
                    opacity = 0,
                    translate = new Translate(0, -240)
                },
                children: Image.Create(
                    className: new ClassName
                    {
                        "banner-notification",
                        "position-absolute",
                        "top-0",
                        "translate-x",
                        "justify-content-center",
                        "align-items-center"
                    },
                    spriteAddress: "UI/notification-small-banner-background",
                    children: VStack.Create(
                        className: "text-paper",
                        children: new Children
                        {
                            // H5.Create(
                            //     text: Props.error
                            //         ? "Error"
                            //         : "Developer Message"),
                            P.Create(text: Props.text)
                        })));
        }

        [RishValueType]
        public struct BannerProps
        {
            public RishString text;
            public NotificationSeverity severity;
        }
    }
}