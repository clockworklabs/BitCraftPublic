using System;
using Motion;
using RishUI;
using RishUI.Events;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class Slider : RishElement<SliderProps, SliderState>, IManualState, IPropsListener<SliderProps>
    {
        private bool Listening { get; set; }
        private int PointerId { get; set; } = -1;

        public Slider()
        {
            RegisterCallback<HoverStartEvent>(OnHoverStart);
            RegisterCallback<HoverEndEvent>(OnHoverEnd);

            RegisterCallback<WheelEvent>(OnWheel);
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
            RegisterCallback<PointerMoveEvent>(OnPointerMove);
            RegisterCallback<PointerCancelEvent>(OnPointerCancel);
        }

        void IManualState.Restart()
        {
            Listening = false;
            PointerId = -1;
        }

        void IPropsListener<SliderProps>.PropsDidChange(SliderProps? prev)
        {
            SetPrevValue(prev?.value ?? Props.value);
        }
        void IPropsListener<SliderProps>.PropsWillChange() { }

        protected override Element Render()
        {
            float prevValue;
            float value;
            if (Props.inRange)
            {
                var range = Props.range.Value;
                var rangeMagnitude = range.y - range.x;
                prevValue = rangeMagnitude > 0 ? Mathf.Clamp01((State.prevValue - range.x) / rangeMagnitude) : 0;
                value = rangeMagnitude > 0 ? Mathf.Clamp01((Props.value - range.x) / rangeMagnitude) : 0;
            }
            else
            {
                prevValue = Mathf.Clamp01(State.prevValue);
                value = Mathf.Clamp01(Props.value);
            }
            var right = Length.Percent((1 - value) * 100);
            var initial = new Initial { right = false };
            var transition = (TransitionDetails)(Mathf.Abs(value - prevValue) > 0.01f ? Spring.Fast : new Tween
            {
                duration = 0,
                ease = Ease.Linear
            });
            var target = new Target { right = right, transition = new Transition { right = transition } };

            var handle = MotionDiv.Create(new MotionDivProps
            {
                attributes = (ClassName)"slider-handle",
                initial = initial,
                animate = target,
                children = new Children
                {
                    Image.Create(
                        spriteAddress: "UI/slider-handle-shadow",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "m-n2",
                            "tint-wine--2"
                        }),
                    Image.Create(
                        spriteAddress: "UI/slider-handle-backdrop",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "tint-white"
                        }),
                    Image.Create(
                        spriteAddress: "UI/slider-handle",
                        className: new ClassName {
                            "absolute-fill",
                            "themed",
                            Props.disabled
                                ? "tint-wine--2"
                                : State.pressed
                                    ? "tint-indigo"
                                    : State.hovered
                                        ? "tint-sea"
                                        : "tint-azure"
                        })
                }
            });

            var notches = Props.showNotches ? Notches.Create(Props) : Element.Null;

            return Image.Create(
                name: Props.attributes.name,
                className: new ClassName(Props.attributes.className)
                {
                    "slider"
                },
                style: Props.attributes.style,
                children: new Children
                {
                    MotionDiv.Create(new MotionDivProps
                    {
                        attributes = (ClassName) "absolute-fill",
                        initial = initial,
                        animate = target,
                        children = Image.Create(
                            spriteAddress: "UI/slider-bar-fill",
                            className: new ClassName
                            {
                                "absolute-fill",
                                "themed",
                                Props.disabled
                                    ? new ClassName
                                    {
                                        "tint-wine--1",
                                        "dm-tint-white--1"
                                    }
                                    : new ClassName {
                                        "tint-sand",
                                        "dm-tint-lavender"
                                    }
                            })
                    }),
                    Image.Create(
                        spriteAddress: "UI/slider-bar-empty",
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            "tint-wine--2"
                        }),
                    notches,
                    handle
                });
        }

        private void OnHoverStart(HoverStartEvent evt)
        {
            if (Props.disabled)
            {
                return;
            }

            SetHovered(true);
        }

        private void OnHoverEnd(HoverEndEvent evt)
        {
            if (Props.disabled)
            {
                return;
            }

            SetHovered(false);
        }

        private void OnWheel(WheelEvent evt)
        {
            if (Props.disabled)
            {
                return;
            }

            var wheelDelta = evt.delta.x;
            if (Mathf.Approximately(wheelDelta, 0))
            {
                return;
            }

            var range = Props.inRange ? Props.range.Value.y - Props.range.Value.x : 1;
            if (range <= 0)
            {
                return;
            }

            var delta = Props.isInteger ? Mathf.Sign(wheelDelta) : wheelDelta;
            var value = Props.value / range + delta;

            RaiseEvent(value);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (Props.disabled || Listening || evt.button != 0)
            {
                return;
            }

            Listening = true;
            PointerId = evt.pointerId;

            CapturePointer(PointerId);

            SetPressed(true);

            OnPosition(evt.localPosition.x);
        }
        private void OnPointerUp(PointerUpEvent evt)
        {
            if (Props.disabled || !Listening || PointerId != evt.pointerId)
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
            if (Props.disabled || !Listening || PointerId != evt.pointerId)
            {
                return;
            }

            OnPosition(evt.localPosition.x);
        }
        private void OnPointerCancel(PointerCancelEvent evt)
        {
            if (Props.disabled || !Listening || PointerId != evt.pointerId)
            {
                return;
            }

            ReleasePointer(PointerId);

            Listening = false;
            PointerId = 0;

            SetPressed(false);

            evt.StopPropagation();
        }

        private void OnPosition(float position)
        {
            var value = Mathf.Clamp01(position / ContentRect.size.x);

            RaiseEvent(value);
        }

        private void RaiseEvent(float value)
        {
            if (Props.inRange)
            {
                var range = Props.range;
                value = (range.Value.y - range.Value.x) * value + range.Value.x;
            }

            if (Props.stepped)
            {
                var min = Props.inRange ? Props.range.Value.x : 0;
                value = Mathf.RoundToInt((value - min) / Props.step) * Props.step + min;
            }

            if (Props is { isInteger: true, inRange: true })
            {
                value = Mathf.RoundToInt(value);
            }

            Props.action?.Invoke(value);
        }

        private partial class Notches : RishElement<SliderProps>
        {
            protected override Element Render()
            {
                if (!Props.inRange)
                {
                    return Element.Null;
                }

                var step = Props is { isInteger: true, step: <= 0 } ? 1 : Props.step;
                if (step <= 0)
                {
                    return Element.Null;
                }

                var children = new Children
                {
                    Div.Create()
                };

                var count = Mathf.FloorToInt((Props.range.Value.y - Props.range.Value.x) / step) - 1;
                for (var i = 0; i < count; i++)
                {
                    children.Add(Div.Create(className: new ClassName
                    {
                        "slider-notch",
                        "themed",
                        "bg-wine--2"
                    }));
                }

                children.Add(Div.Create());

                return HStack.Create(
                    className: new ClassName { "absolute-fill", "my-h1", "justify-content-between", "align-items-stretch" },
                    children: children);
            }
        }
    }

    [RishValueType]
    public struct SliderProps
    {
        /// <summary>
        /// Slider is still a Game Element. We should only use the attributes for width when necessary.
        /// </summary>
        [Expand]
        public VisualAttributes attributes;

        public bool disabled;

        public float value;
        public Vector2? range;
        public float step;
        public bool isInteger;
        [IgnoreComparison]
        public Action<float> action;
        public bool showNotches;

        public bool inRange => range.HasValue && range.Value.x <= range.Value.y;
        public bool stepped => step > 0 && step < (inRange ? range.Value.y - range.Value.x : 1);
    }

    [RishValueType]
    public struct SliderState
    {
        public bool hovered;
        public bool pressed;

        public float prevValue;
    }
}