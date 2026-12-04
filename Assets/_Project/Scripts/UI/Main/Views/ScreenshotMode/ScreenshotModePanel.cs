using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class ScreenshotModePanel : RishElement<NoProps, ScreenshotModePanelState>
    {
        protected override Element Render()
        {
            if (State.hidden) return Element.Null;

            var bottom = MotionDiv.Create(
                key: 2,
                className: new ClassName
                {
                    "position-absolute",
                    "bottom-0",
                    "mb-3",
                    "left-50",
                    "translate-x"
                },
                initial: new Initial
                {
                    opacity = 0,
                },
                animate: new Target
                {
                    opacity = 1,
                    // transition = new Transition(new TransitionDetails(){delay = 3})
                },
                exit: new Target
                {
                    opacity = 0
                },
                children: new Children()
                {
                    SimpleContainer.Create(
                        className: "p-3",
                        context: UIContext.HUD,
                        content: HStack.Create(
                            className: new ClassName
                            {
                                "align-items-center",
                                "themed",
                                "text-azure"
                            },
                            gap: 3,
                            children: new Children
                            {
                                BadgeLabel.Create(badge: BasicIcons.RightClick, label: "Rotate", bold: true),
                                HStack.Create(gap: 1, className:  "align-items-center",
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.LeftAlt),
                                        H6.Create(text: "+"),
                                        BadgeLabel.Create(badge: BasicIcons.RightClick, label: "Gaze", bold: true),
                                    }),
                                BadgeLabel.Create(badge: BasicIcons.ScrollWheel, label: "Zoom", bold: true),
                                HStack.Create(gap: 1, className:  "align-items-center",
                                    children: new Children
                                    {
                                        KeyBadge.Create(keyCode: KeyCode.LeftAlt),
                                        H6.Create(text: "+"),
                                        BadgeLabel.Create(badge: BasicIcons.ScrollWheel, label: "Depth of Field", bold: true),
                                    }),
                                HStack.Create(className: "align-items-center", gap: 1, children: new Children
                                {
                                    KeyBadge.Create(keyCode: KeyCode.Escape),
                                    H6.Create(text: "Return to Game")
                                }),
                            })),
                    Div.Create(className:"screenshot-instructions-close-btn-div", children: CloseButton.Create(color: CloseButton.Color.Paper, action: Sappy.Close))
                });

            return SelectorContext.Create(className: "absolute-fill", children: new Children
            {
                bottom,
            });
        }

        [SapTarget]
        private void Close()
        {
            SetHidden(true);
        }

    }

    [RishValueType]
    public struct ScreenshotModePanelState
    {
        public bool hidden;
    }
}