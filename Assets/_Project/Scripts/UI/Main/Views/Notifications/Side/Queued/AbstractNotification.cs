using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class AbstractNotification : RishElement<AbstractNotificationProps>
        {
            public enum TagColor { Yellow, Sea }

            protected override Element Render() => AbstractButton.Create(
                action: Sappy.DoAction,
                normal: Div.Create(
                    className: "pointer-detection",
                    children: new Children
                    {
                        SimpleContainer.Create(
                            className: new ClassName
                            {
                                "queued-notification",
                                "px-2"
                            },
                            context: UIContext.HUD,
                            content: Div.Create(
                                className: new ClassName
                                {
                                    "themed",
                                    "text-azure",
                                    "flex-grow-1",
                                    "flex-direction-row"
                                },
                                children: Props.content)),
                        Square.Create(
                            className: new ClassName
                            {
                                "queued-notification-tag",
                                "position-absolute",
                                Props.tagColor switch
                                {
                                    TagColor.Yellow => "tint-yellow",
                                    TagColor.Sea => "tint-sea"
                                },
                                "text-white",
                                "flex-row"
                            },
                            radius: 1,
                            children: HStack.Create(
                                children: new Children
                                {
                                    HStack.Create(
                                        gap: 2,
                                        className: new ClassName {
                                            "px-2",
                                            "align-items-center"
                                        },
                                        children: new Children
                                        {
                                            Icon.Create(size: 2, symbol: Props.tagIcon),
                                            H6.Create(text: Props.tagTitle)
                                        }),
                                    Square.Create(
                                        className: new ClassName
                                        {
                                            Props.tagColor switch
                                            {
                                                TagColor.Yellow => "tint-mud",
                                                TagColor.Sea => "tint-azure"
                                            },
                                            "px-2",
                                            "justify-content-center"
                                        },
                                        children: H6.Create(text: $"{{0}}/{{1}}|~{Props.index}|~{Props.total}"))
                                }))
                    }));

            [SapTarget]
            private void DoAction()
            {
                if (!UIState.IsInspectEntityModifierDown) return;
                Action();
            }
        }

        [RishValueType]
        public struct AbstractNotificationProps
        {
            public RishString tagIcon;
            public RishString tagTitle;
            public AbstractNotification.TagColor tagColor;
            public int index;
            public int total;
            public Element content;

            [IgnoreComparison]
            public Action action;
        }
    }
}