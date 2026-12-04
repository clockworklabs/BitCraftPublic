using System;
using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class ChatArea
    {
        public partial class Resizer : RishElement<ResizerProps, ResizerState>
        {
            public enum Corner { TopRight, BottomRight, BottomLeft, TopLeft }

            private bool Listening { get; set; }
            private int PointerId { get; set; }

            public Resizer()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);

                RegisterCallback<PointerDownEvent>(OnPointerDown);
                RegisterCallback<PointerUpEvent>(OnPointerUp);
                RegisterCallback<PointerCancelEvent>(OnPointerCancel);
                RegisterCallback<PointerMoveEvent>(OnPointerMove);
            }

            protected override Element Render()
            {
                var resizer = Square.Create(
                    className: new ClassName
                    {
                        "btn-small",
                        "align-items-center",
                        "justify-content-center",
                        "btn-icon",
                        "p-0",
                        Props.context == UIContext.Modal ? "themed" : string.Empty,
                        "pointer-detection",
                        State.pressed
                            ? Props.context == UIContext.HUD ? "tint-white" : "tint-azure"
                            : State.hovered
                                ? Props.context == UIContext.HUD ? "tint-white--50" : "tint-azure--5"
                                : Props.context == UIContext.HUD
                                    ? "tint-white--20"
                                    : "tint-azure--2",
                        Props.context == UIContext.HUD ? "text-white" : "text-azure"
                    },
                    outline: true,
                    children: Icon.Create(size: 3, symbol: BasicIcons.CornerGrab));

                return Props.context == UIContext.HUD
                    ? Div.Create(
                        children: new Children
                        {
                            Square.Create(className: new ClassName
                            {
                                "absolute-fill",
                                "tint-wine--30"
                            }),
                            resizer
                        })
                    : resizer;
            }

            private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);
            private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);

            private void OnPointerDown(PointerDownEvent evt)
            {
                if (Listening)
                {
                    return;
                }

                Listening = true;
                PointerId = evt.pointerId;

                CapturePointer(PointerId);

                SetPressed(true);

                // evt.StopPropagation();
            }

            private void OnPointerUp(PointerUpEvent evt)
            {
                if (!Listening || PointerId != evt.pointerId)
                {
                    return;
                }

                ReleasePointer(PointerId);

                Listening = false;
                PointerId = 0;

                SetPressed(false);

                evt.StopPropagation();
            }

            private void OnPointerCancel(PointerCancelEvent evt)
            {
                if (!Listening || PointerId != evt.pointerId)
                {
                    return;
                }

                ReleasePointer(PointerId);

                Listening = false;
                PointerId = 0;

                SetPressed(false);

                evt.StopPropagation();
            }

            private void OnPointerMove(PointerMoveEvent evt)
            {
                if (!Listening || PointerId != evt.pointerId)
                {
                    return;
                }

                var inputDelta = evt.deltaPosition;

                OnResize(Props.corner switch
                {
                    Corner.TopRight => new Vector2(inputDelta.x, -inputDelta.y),
                    Corner.BottomRight => new Vector2(inputDelta.x, inputDelta.y),
                    Corner.BottomLeft => new Vector2(-inputDelta.x, inputDelta.y),
                    Corner.TopLeft => new Vector2(-inputDelta.x, -inputDelta.y)
                });

                evt.StopPropagation();
            }
        }

        [RishValueType]
        public struct ResizerProps
        {
            public Resizer.Corner corner;
            public UIContext context;

            public Action<Vector2> onResize;
        }

        [RishValueType]
        public struct ResizerState
        {
            public bool hovered;
            public bool pressed;
        }
    }
}