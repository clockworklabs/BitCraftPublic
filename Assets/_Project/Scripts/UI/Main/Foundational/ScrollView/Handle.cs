using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;
using StyleLength = RishUI.StyleLength;

namespace BitCraft.UI.Randy
{
    public partial class ScrollBar
    {
        private partial class Handle : RishElement<ScrollBarProps>, IMountingListener
        {
            private ScrollBar ScrollBar { get; set; }

            private int PointerId { get; set; } = -1;

            public Handle()
            {
                RegisterCallback<PointerDownEvent>(OnPointerDown);
                RegisterCallback<PointerUpEvent>(OnPointerUp);
                RegisterCallback<PointerMoveEvent>(OnPointerMove);
                RegisterCallback<PointerCancelEvent>(OnPointerCancel);

                RegisterCallback<HideDropdownEvent>(OnHideDropdownEvent, EventPhase.AtTargetOnly);
            }

            void IMountingListener.ElementDidMount()
            {
                PointerId = -1;
                ScrollBar = GetFirstAncestorOfType<ScrollBar>();
            }
            void IMountingListener.ElementWillUnmount() { }

            protected override Element Render()
            {
                var fullyContained = Props.projectedContentSize < Props.viewportSize;

                var isVertical = Props.direction == ScrollView.Direction.Vertical;

                var t = fullyContained ? 0 : Props.position / (Props.projectedContentSize - Props.viewportSize);
                var tPercent = Length.Percent(t * 100);

                var s = fullyContained ? 1 : Props.viewportSize / Props.projectedContentSize;
                var sPercent = Length.Percent(s * 100);

                var translatePercent = Length.Percent((Props.inverted ? t : -t) * 100);

                return Div.Create(
                    className: new ClassName
                    {
                        "position-absolute",
                        isVertical
                            ? new ClassName
                            {
                                "vertical-scrollbar",
                                "left-0"
                            }
                            : new ClassName
                            {
                                "horizontal-scrollbar",
                                "top-0"
                            }
                    },
                    style: new Style
                    {
                        height = isVertical ? sPercent : default(StyleLength),
                        width = !isVertical ? sPercent : default(StyleLength),
                        top = isVertical && !Props.inverted ? tPercent : default(StyleLength),
                        bottom = isVertical && Props.inverted ? tPercent : default(StyleLength),
                        left = !isVertical && !Props.inverted ? tPercent : default(StyleLength),
                        right = !isVertical && Props.inverted ? tPercent : default(StyleLength),
                        translate = new Translate(isVertical ? 0 : translatePercent, isVertical ? translatePercent : 0, 0)
                    },
                    children: Image.Create(
                        spriteAddress: isVertical
                            ? "UI/scrollbar-handle-track-vertical"
                            : "UI/scrollbar-handle-track-horizontal",
                        className: new ClassName
                        {
                            "absolute-fill",
                            Props.context == UIContext.Modal
                                ? new ClassName {
                                    "themed",
                                    "tint-azure"
                                }
                                : "tint-white"
                        }));
            }

            private void OnPointerDown(PointerDownEvent evt)
            {
                if (PointerId >= 0 || evt.button != 0)
                {
                    return;
                }

                PointerId = evt.pointerId;

                CapturePointer(PointerId);

                evt.StopPropagation();
            }
            private void OnPointerUp(PointerUpEvent evt)
            {
                if (PointerId != evt.pointerId)
                {
                    return;
                }

                ReleasePointer(PointerId);

                PointerId = -1;

                evt.StopPropagation();
            }
            private void OnPointerMove(PointerMoveEvent evt)
            {
                if (PointerId != evt.pointerId)
                {
                    return;
                }

                var delta = Props.direction == ScrollView.Direction.Vertical
                    ? evt.deltaPosition.y / ScrollBar.ContentRect.height
                    : evt.deltaPosition.x / ScrollBar.ContentRect.width;
                if (Mathf.Approximately(delta, 0))
                {
                    return;
                }

                OnDrag(delta * Props.projectedContentSize);

                evt.StopPropagation();
            }
            private void OnPointerCancel(PointerCancelEvent evt)
            {
                if (PointerId != evt.pointerId)
                {
                    return;
                }

                ReleasePointer(PointerId);

                PointerId = 0;

                evt.StopPropagation();
            }

            private void OnDrag(float delta) => Props.onDragAction?.Invoke(delta, false);

            private void OnHideDropdownEvent(HideDropdownEvent evt) => evt.StopPropagation();
        }
    }
}