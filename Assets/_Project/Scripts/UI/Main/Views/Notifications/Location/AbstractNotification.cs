using Motion;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class LocationNotifications
    {
        public partial class AbstractNotification : RishElement<AbstractNotificationProps, AbstractNotificationState>, IMountingListener
        {
            private CountdownId Countdown { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                Countdown.Stop();
            }

            protected override Element Render() => FadeDiv.Create(
                className: new ClassName
                {
                    "location-notification",
                    "align-items-start",
                    "text-white",
                    "position-absolute",
                    "left-50",
                    "translate-x"
                },
                visible: State.visible,
                preset: FadeDiv.Preset.Fast,
                onAnimateComplete: OnAnimateComplete,
                children: new Children
                {
                    Props.empireEntityId > 0
                        ? EmpireEmblem.Create(
                            containerClassName: new ClassName
                            {
                                "location-notification-emblem-container",
                                "position-absolute",
                                "left-50",
                                "translate-x"
                            },
                            emblemClassName: "flex-grow-1",
                            containerSpriteAddress: "UI/notification-enterexit-emblem-background",
                            empireEntityId: Props.empireEntityId)
                        : Element.Null,
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "location-notification-pattern",
                            "mn-1",
                            "position-absolute"
                        },
                        initial: new Initial
                        {
                            translate = new Translate(0, 0, 0),
                            right = Length.Percent(50)
                        },
                        animate: State.visible
                            ? new Target
                            {
                                translate = new Translate(-Spacer.V5().GetSizeInPixels(), 0, 0),
                                right = Length.Percent(100)
                            }
                            : new Target
                            {
                                translate = new Translate(0, 0, 0),
                                right = Length.Percent(50)
                            },
                        children: Image.Create(className: "absolute-fill", spriteAddress: "UI/notification-enterexit-pattern")),
                    VStack.Create(
                        className: new ClassName
                        {
                            "flex-grow-1",
                            "align-items-center"
                        },
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(text: Props.isLeaving ? "Leaving" : "Entering"),
                            MotionDiv.Create(
                                className: "flex-grow-1",
                                initial: new Initial
                                {
                                    scale = new Vector3(1, 0, 1)
                                },
                                animate: State.visible
                                    ? new Target
                                    {
                                        scale = Vector3.one
                                    }
                                    : new Target
                                    {
                                        scale = new Vector3(1, 0, 1)
                                    },
                                children: H2.Create(text: Props.name)),
                            Props.subtitle.IsEmpty ? Element.Null : H4.Create(text: Props.subtitle),
                            Props is { isHome: true, isLeaving: false }
                                ? Square.Create(
                                    className: new ClassName
                                    {
                                        "p-3",
                                        "tint-gold"
                                    },
                                    children: new Children
                                    {
                                        Image.Create(
                                            className: new ClassName
                                            {
                                                "absolute-fill",
                                                "tint-butter--50"
                                            },
                                            spriteAddress: "UI/notification-enterexit-welcomehome-background",
                                            scaleMode: ScaleMode.ScaleToFit),
                                        H5.Create(text: "Welcome Home")
                                    })
                                : Element.Null
                        }),
                    MotionDiv.Create(
                        className: new ClassName
                        {
                            "location-notification-pattern",
                            "mirror-x",
                            "mn-1",
                            "position-absolute"
                        },
                        initial: new Initial
                        {
                            translate = new Translate(0, 0, 0),
                            left = Length.Percent(50)
                        },
                        animate: State.visible
                            ? new Target
                            {
                                translate = new Translate(Spacer.V5().GetSizeInPixels(), 0, 0),
                                left = Length.Percent(100)
                            }
                            : new Target
                            {
                                translate = new Translate(0, 0, 0),
                                left = Length.Percent(50)
                            },
                        children: Image.Create(className: "absolute-fill", spriteAddress: "UI/notification-enterexit-pattern"))
                });

            private void OnAnimateComplete()
            {
                if (State.visible)
                {
                    Countdown = DoMotion.Countdown(6, Hide);
                }
                else
                {
                    Dequeue();
                }
            }

            private void Hide() => SetVisible(false);

            private void Dequeue() => GetFirstAncestorOfType<LocationNotifications>()?.Dequeue();
        }

        [RishValueType]
        public struct AbstractNotificationProps
        {
            public RishString name;
            public bool isLeaving;
            public RishString subtitle;
            public ulong empireEntityId;
            public bool isHome;
        }

        [RishValueType]
        public struct AbstractNotificationState
        {
            public bool visible;

            [Default]
            private static AbstractNotificationState Default => new() { visible = true };
        }
    }
}