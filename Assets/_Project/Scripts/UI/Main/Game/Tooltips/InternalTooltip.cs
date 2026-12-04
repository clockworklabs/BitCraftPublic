using System;
using Motion;
using RishUI;
using Roots;
using RishUI.Events;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class GameTooltip
    {
        private partial class InternalTooltip : RishElement<InternalTooltipProps, InternalTooltipState>, IMountingListener, IPropsListener
        {
            private VisualElement AppRoot { get; set; }
            private int FlipCount { get; set; }

            public InternalTooltip()
            {
                RegisterCallback<VisualChangeEvent>(OnVisualChange, EventPhase.AtTargetOnly);
            }

            void IMountingListener.ElementDidMount()
            {
                FlipCount = 0;

                var appRoot = GetFirstAncestorOfType<VisualElement>();
                while (appRoot.parent != null)
                {
                    appRoot = appRoot.parent;
                }

                AppRoot = appRoot;
            }
            void IMountingListener.ElementWillUnmount() { }

            void IPropsListener.PropsDidChange()
            {
                if (State.anchor.HasValue && State.anchor == Props.anchor) return;

                FlipCount = 0;
                SetAnchor(Props.anchor);
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => TooltipsContext.Create(
                className: new ClassName
                {
                    "position-absolute",
                    State.anchor switch
                    {
                        TooltipAnchor.Top => new ClassName
                        {
                            "tooltip-top",
                            "tooltip-b"
                        },
                        TooltipAnchor.RightTop => new ClassName
                        {
                            "tooltip-right",
                            "tooltip-a"
                        },
                        TooltipAnchor.RightMiddle => new ClassName
                        {
                            "tooltip-right",
                            "tooltip-b"
                        },
                        TooltipAnchor.RightBottom => new ClassName
                        {
                            "tooltip-right",
                            "tooltip-c"
                        },
                        TooltipAnchor.Bottom => new ClassName
                        {
                            "tooltip-bottom",
                            "tooltip-b"
                        },
                        TooltipAnchor.LeftBottom => new ClassName
                        {
                            "tooltip-left",
                            "tooltip-a"
                        },
                        TooltipAnchor.LeftMiddle => new ClassName
                        {
                            "tooltip-left",
                            "tooltip-b"
                        },
                        TooltipAnchor.LeftTop => new ClassName
                        {
                            "tooltip-left",
                            "tooltip-c"
                        },
                    },
                    Props.interactable ? "pointer-detection" : "pointer-none"
                },
                children: MotionDiv.Create(
                    initial: new Initial { opacity = 0 },
                    animate: new Target
                    {
                        opacity = 1,
                        transition = new Transition
                        {
                            defaultTransition = new TransitionDetails(new Tween
                            {
                                ease = Ease.Back,
                                duration = 0.5f
                            })
                        }
                    },
                    exit: new Target
                    {
                        opacity = 0,
                        transition = new Transition
                        {
                            defaultTransition = new TransitionDetails(new Tween
                            {
                                ease = Ease.Back,
                                duration = 0.5f
                            })
                        }
                    },
                    children: Props.anchor != State.anchor && Props.flippedContent.IsValid ? Props.flippedContent : Props.content
                ));

            private void OnVisualChange(VisualChangeEvent evt)
            {
                var contextSize = AppRoot.contentRect.size;
                var worldRect = AppRoot.WorldToLocal(WorldLayout);

                switch (State.anchor)
                {
                    case TooltipAnchor.Top:
                        if (worldRect.yMin < 0)
                        {
                            Flip();
                        }
                        break;
                    case TooltipAnchor.RightTop or TooltipAnchor.RightMiddle or TooltipAnchor.RightBottom:
                        if (worldRect.xMax > contextSize.x)
                        {
                            Flip();
                        }
                        break;
                    case TooltipAnchor.Bottom:
                        if (worldRect.yMax > contextSize.y)
                        {
                            Flip();
                        }
                        break;
                    case TooltipAnchor.LeftBottom or TooltipAnchor.LeftMiddle or TooltipAnchor.LeftTop:
                        if (worldRect.xMin < 0)
                        {
                            Flip();
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            private void Flip()
            {
                if (FlipCount > 1)
                {
                    return;
                }

                FlipCount++;

                SetAnchor(State.anchor.Value.Flip());
            }
        }

        [RishValueType]
        public struct InternalTooltipProps
        {
            public TooltipAnchor anchor;
            public bool interactable;
            public Element content;
            public Element flippedContent;
        }

        [RishValueType]
        public struct InternalTooltipState
        {
            public TooltipAnchor? anchor;
        }
    }
}