using System;
using Motion;
using RishUI;
using Roots;
using Sappy;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class SmallButton
    {
        public enum VisualState { Normal, Hovered, Pressed, Disabled }

        public partial class Content : RishElement<ContentProps, ContentState>, IPropsListener<ContentProps>
        {
#if UNITY_EDITOR
            private const float HoldTime = 0.5f;
#else
            private const float HoldTime = 2f;
#endif

            private TweenAnimationId<float> HoldTweenId { get; set; }

            public Content()
            {
                RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }

            void IPropsListener<ContentProps>.PropsDidChange(ContentProps? prev)
            {
                if (prev.HasValue && prev.Value.irreversible == Props.irreversible && prev.Value.state == Props.state) return;

                HoldTweenId.Stop();
                if (Props is { irreversible: true, state: VisualState.Pressed })
                {
                    SetHoldTime(0);
                    HoldTweenId = DoMotion.Tween(Sappy.GetHoldTime, SappyState.SetHoldTime, HoldTime, HoldTime).SetEase(Ease.CubicOut).OnComplete(Sappy.DoAction);
                }
            }
            void IPropsListener<ContentProps>.PropsWillChange()
            {
                HoldTweenId.Stop();
            }

            protected override Element Render()
            {
                var isIcon = !Props.icon.IsEmpty && Props.label.IsEmpty;
                var content = HStack.Create(
                    className: "align-items-center",
                    gap: 2,
                    children: new Children
                    {
                        Props.pip > 0
                            ? Pip.Create(counter: Props.pip)
                            : Element.Null,
                        Props.icon.IsEmpty
                            ? Element.Null
                            : Icon.Create(size: 3, symbol: Props.icon),
                        Props.label.IsEmpty
                            ? Element.Null
                            : H5.Create(
                                className: new ClassName
                                {
                                    "text-nowrap",
                                    "text-ellipsis-end"
                                },
                                text: Props.label)
                    });

                var hudContext = Props.context == UIContext.HUD;
                var isPrimary = Props.type == Type.Primary && !hudContext;

                var visualState = Props.state == VisualState.Pressed && State.holdTime >= HoldTime ? VisualState.Normal : Props.state;

                // var irreversibleRight = (1 - State.holdTime / HoldTime) * 100;
                var irreversibleRight = (1 - State.holdTime / HoldTime) * State.width;

                var btn = Square.Create(
                    name: Props.attributes.name,
                    className: Props.attributes.className + new ClassName
                    {
                        "btn-small",
                        "align-items-center",
                        "justify-content-center",
                        isIcon
                            ? new ClassName
                            {
                                "btn-icon",
                                "p-0"
                            }
                            : "px-2",
                        !hudContext && !Props.irreversible ? "themed" : string.Empty,
                        "pointer-detection",
                        visualState switch
                        {
                            VisualState.Normal =>
                                isPrimary
                                    ? Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-red",
                                            "text-white"
                                        }
                                        : new ClassName
                                        {
                                            "tint-azure",
                                            "text-paper"
                                        }
                                    : Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-red--2",
                                            "text-red"
                                        }
                                        : hudContext
                                            ? new ClassName
                                            {
                                                "tint-white--20",
                                                "text-white"
                                            }
                                            : new ClassName
                                            {
                                                "tint-azure--2",
                                                "text-azure"
                                            },
                            VisualState.Hovered =>
                                isPrimary
                                    ? Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-pink",
                                            "text-white"
                                        }
                                        : new ClassName
                                        {
                                            "tint-sea",
                                            "text-sand"
                                        }
                                    : Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-red--5",
                                            "text-red"
                                        }
                                        : hudContext
                                            ? new ClassName
                                            {
                                                "tint-white--50",
                                                "text-white"
                                            }
                                            : new ClassName
                                            {
                                                "tint-azure--5",
                                                "text-azure"
                                            },
                            VisualState.Pressed =>
                                isPrimary
                                    ? Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-pink",
                                            "text-white"
                                        }
                                        : new ClassName
                                        {
                                            "tint-indigo",
                                            "text-sand"
                                        }
                                    : Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-red--5",
                                            "text-red"
                                        }
                                        : hudContext
                                            ? new ClassName
                                            {
                                                "tint-white",
                                                "text-white"
                                            }
                                            : new ClassName
                                            {
                                                "tint-azure",
                                                "text-azure"
                                            },
                            VisualState.Disabled =>
                                isPrimary
                                    ? Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-maroon--2",
                                            "text-white"
                                        }
                                        : new ClassName
                                        {
                                            "tint-wine--2",
                                            "dm-tint-jasmine--1",
                                            "text-azure"
                                        }
                                    : Props.irreversible
                                        ? new ClassName
                                        {
                                            "tint-red--2",
                                            "text-red--2"
                                        }
                                        : hudContext
                                            ? new ClassName
                                            {
                                                "tint-white--20",
                                                "text-white--20"
                                            }
                                            : new ClassName
                                            {
                                                "tint-azure--2",
                                                "dm-tint-paper--1",
                                                "text-azure--2",
                                                "dm-text-paper--1"
                                            }
                        }
                    },
                    style: Props.attributes.style,
                    outline: !isPrimary,
                    children: new Children
                    {
                        Props.irreversible && visualState == VisualState.Pressed
                            ? Div.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "overflow-hidden"
                                },
                                style: new Style
                                {
                                    // right = Length.Percent(irreversibleRight)
                                    right = irreversibleRight
                                },
                                children: Square.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        isPrimary ? "tint-maroon" : "tint-red"
                                    },
                                    style: new Style
                                    {
                                        // right = irreversibleRight < 100 ? Length.Percent(-irreversibleRight / (1 - irreversibleRight / 100)) : 0
                                        right = -irreversibleRight
                                    },
                                    outline: !isPrimary))
                            : Element.Null,
                        content
                    });

                if (hudContext)
                {
                    return Div.Create(children: new Children
                    {
                        Square.Create(
                            className: new ClassName
                            {
                                "absolute-fill",
                                "tint-wine--30"
                            }),
                        btn
                    });
                }

                return btn;
            }

            [SapTarget]
            private void DoAction()
            {
                GetFirstAncestorOfType<SmallButton>()?.Action();

                SetHoldTime(0);
            }

            private void OnGeometryChanged(GeometryChangedEvent evt) => SetWidth(evt.newRect.width);

            [SapTarget]
            private float GetHoldTime() => State.holdTime;
        }

        [RishValueType]
        public struct ContentProps
        {
            public VisualAttributes attributes;

            public UIContext context;
            public Type type;
            public VisualState state;

            public bool irreversible;

            public RishString icon;
            public RishString label;
            public int pip;
        }

        [RishValueType]
        public struct ContentState
        {
            public float width;
            public float holdTime;
        }
    }
}