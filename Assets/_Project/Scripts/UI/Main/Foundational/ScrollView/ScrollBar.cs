using System;
using RishUI;
using RishUI.Events;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;
using StyleLength = RishUI.StyleLength;

namespace BitCraft.UI.Randy
{
    public partial class ScrollBar : RishElement<ScrollBarProps>
    {
        public ScrollBar()
        {
            RegisterCallback<PointerDownEvent>(OnPointerDown);

            RegisterCallback<HideDropdownEvent>(OnHideDropdownEvent, EventPhase.AtTargetOnly);
        }

        protected override Element Render()
        {
            var fullyContained = Props.projectedContentSize <= Props.viewportSize;
            if (fullyContained) return Element.Null;// TODO: Maybe we want to force show it in some cases?

            var position = Props.scrollBarPosition == ScrollView.ScrollBarPosition.Default
                ? Props.direction == ScrollView.Direction.Vertical
                    ? ScrollView.ScrollBarPosition.Right
                    : ScrollView.ScrollBarPosition.Bottom
                : Props.scrollBarPosition;

            if (position == ScrollView.ScrollBarPosition.Hidden) return Element.Null;

            var isVertical = position != ScrollView.ScrollBarPosition.Bottom;

            return Image.Create(
                spriteAddress: isVertical
                    ? "UI/scrollbar-handle-track-vertical"
                    : "UI/scrollbar-handle-track-horizontal",
                className: new ClassName
                {
                    "position-absolute",
                    Props.context == UIContext.Modal
                        ? new ClassName {
                            "themed",
                            "tint-wine--1"
                        }
                        : "tint-white--1",
                    isVertical
                        ? new ClassName
                        {
                            "vertical-scrollbar",
                            "h-100",
                            position == ScrollView.ScrollBarPosition.Right
                                ? Props.overlapContent
                                    ? "right-0"
                                    : new ClassName
                                    {
                                        "left-100",
                                        "ml-1"
                                    }
                                : Props.overlapContent
                                    ? "left-0"
                                    : new ClassName
                                    {
                                        "right-100",
                                        "mr-3"
                                    }
                        }
                        : new ClassName
                        {
                            "horizontal-scrollbar",
                            "w-100",
                            Props.overlapContent
                                ? "bottom-0"
                                : new ClassName
                                {
                                    "top-100",
                                    "mt-1"
                                }
                        },
                    "pointer-detection"
                },
                children: Handle.Create(new ScrollBarProps(Props)
                {
                    onDragAction = Sappy.OnDrag
                }));
        }

        private void OnDrag(float delta) => OnDrag(delta, true);
        [SapTarget]
        private void OnDrag(float delta, bool animate) => OnDragAction(delta, animate);

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button != 0)
            {
                return;
            }

            var p = Props.direction == ScrollView.Direction.Vertical ? evt.localPosition.y / ContentRect.height : evt.localPosition.x / ContentRect.width;
            var target = (Props.projectedContentSize - Props.viewportSize) * p;

            evt.StopPropagation();

            OnDrag(target - Props.position);
        }

        private void OnHideDropdownEvent(HideDropdownEvent evt) => evt.StopPropagation();
    }

    [RishValueType]
    public struct ScrollBarProps
    {
        public UIContext context;
        public ScrollView.ScrollBarPosition scrollBarPosition;
        public ScrollView.Direction direction;

        public float position;
        public float viewportSize;
        public float actualContentSize;
        public float projectedContentSize;
        public bool inverted;
        public bool overlapContent;

        [IgnoreComparison]
        public Action<float, bool> onDragAction;

        public ScrollBarProps(ScrollBarProps other)
        {
            context = other.context;
            scrollBarPosition = other.scrollBarPosition;
            direction = other.direction;
            position = other.position;
            inverted = other.inverted;
            viewportSize = other.viewportSize;
            actualContentSize = other.actualContentSize;
            projectedContentSize = other.projectedContentSize;
            onDragAction = other.onDragAction;
            overlapContent = other.overlapContent;
        }
    }
}