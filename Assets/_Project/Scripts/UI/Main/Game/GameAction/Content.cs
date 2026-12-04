using System;
using Motion;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class GameAction
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener, IPropsListener<ContentProps>
        {
            public enum ContentVisualState { Normal, Hovered, Pressed, Disabled, Display, Error, CoolingDown, Glow }

            private TweenAnimationId<float> GlowTween { get; set; }

            void IMountingListener.ElementDidMount() { }
            void IMountingListener.ElementWillUnmount()
            {
                GlowTween.Stop();
            }

            void IPropsListener<ContentProps>.PropsDidChange(ContentProps? prev)
            {
                if (Props.cooldown <= 0 && prev.HasValue && prev.Value.cooldown > 0)
                {
                    SetGlowT(0);
                    GlowTween.Stop();
                    GlowTween = DoMotion.Tween(Sappy.GetGlowT, SappyState.SetGlowT, 1, 0.5f, Ease.Linear);
                }
            }
            void IPropsListener<ContentProps>.PropsWillChange() { }

            protected override Element Render()
            {
                if (Props.icon.IsEmpty && Props.spriteAddress.IsEmpty)
                {
                    return Image.Create(
                        className: new ClassName
                        {
                            "game-action",
                            "tint-wine--30",
                            Props.blockRaycast ? "pointer-detection" : null
                        },
                        spriteAddress: "UI/action-empty");
                }

                Element content;
                Element glowContent;
                if (Props.visualState == VisualState.Display)
                {
                    content = CreateContent(key: 1, visualState: ContentVisualState.Display);
                    glowContent = Element.Null;
                }
                else
                {
                    var coolingDown = Props.cooldown > 0;
                    var isDisabled = Props.visualState == VisualState.Disabled || Props.count.HasValue && Props.count.Value <= 0;

                    content = CreateContent(
                        key: 1,
                        visualState: isDisabled
                            ? ContentVisualState.Disabled
                            : coolingDown
                                ? ContentVisualState.CoolingDown
                                : Props.error != ErrorType.None
                                    ? ContentVisualState.Error
                                    : Props.visualState switch
                                    {
                                        VisualState.Normal => ContentVisualState.Normal,
                                        VisualState.Hovered => ContentVisualState.Hovered,
                                        VisualState.Pressed => ContentVisualState.Pressed
                                    });

                    if (Props.globalCooldown > 0 && !isDisabled && !coolingDown)
                    {
                        content = Div.Create(
                            className: "absolute-fill",
                            key: 1,
                            children: new Children
                            {
                                Div.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "overflow-hidden"
                                    },
                                    style: new Style
                                    {
                                        top = Length.Percent((1 - Props.globalCooldown) * 100)
                                    },
                                    children: Div.Create(
                                        className: new ClassName
                                        {
                                            "game-action",
                                            "position-absolute",
                                            "bottom-0"
                                        },
                                        children: CreateContent(key: 2, visualState: ContentVisualState.Disabled))),
                                Div.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "overflow-hidden"
                                    },
                                    style: new Style
                                    {
                                        bottom = Length.Percent(Props.globalCooldown * 100)
                                    },
                                    children: Div.Create(
                                        className: new ClassName
                                        {
                                            "game-action",
                                            "position-absolute"
                                        },
                                        children: content))
                            });
                    }

                    var glowOpacity = isDisabled || coolingDown ? 0 : Mathf.Sin(State.glowT * Mathf.PI);

                    glowContent = glowOpacity > 0
                        ? CreateContent(key: 2, visualState: ContentVisualState.Glow, glowOpacity)
                        : Element.Null;
                }

                return Div.Create(
                    className: new ClassName
                    {
                        "game-action",
                        Props.blockRaycast ? "pointer-detection" : null
                    },
                    children: new Children
                    {
                        content,
                        glowContent
                    });
            }

            [RequiresManagedContext]
            private Element CreateContent(ulong key, ContentVisualState visualState, float opacity = 1) => Image.Create(
                key: key,
                className: new ClassName
                {
                    "absolute-fill",
                    visualState switch
                    {
                        ContentVisualState.Normal or ContentVisualState.CoolingDown => Props.ongoing ? "tint-indigo" : "tint-azure--6",
                        ContentVisualState.Hovered => "tint-sea--6",
                        ContentVisualState.Pressed => "tint-indigo--6",
                        ContentVisualState.Disabled => "tint-wine--6",
                        ContentVisualState.Display => "tint-azure",
                        ContentVisualState.Error => "tint-maroon--6",
                        ContentVisualState.Glow => "tint-yellow",
                    }
                },
                style: new Style { opacity = opacity },
                spriteAddress: "UI/action-container",
                children: Image.Create(
                    key: 1,
                    className: new ClassName
                    {
                        "absolute-fill",
                        "m-h1",
                        "align-items-center",
                        "justify-content-center",
                        Props.active || Props.ongoing
                            ? "tint-sand"
                            : visualState switch
                            {
                                ContentVisualState.Disabled or ContentVisualState.CoolingDown => "tint-white--3",
                                ContentVisualState.Error => "tint-white--2",
                                ContentVisualState.Glow => "tint-mustard",
                                _ => "tint-white"
                            },
                        visualState is ContentVisualState.Disabled or ContentVisualState.CoolingDown
                            ? "text-white--3"
                            : Props.ongoing
                                ? "text-sand"
                                : visualState switch
                                {
                                    ContentVisualState.Error => "text-white--2",
                                    _ => "text-white"
                                }
                    },
                    spriteAddress: "UI/action-stroke",
                    children: new Children
                    {
                        Props.icon.IsEmpty
                            ? Image.Create(
                                className: new ClassName
                                {
                                    "game-action-sprite",
                                    visualState switch
                                    {
                                        ContentVisualState.Disabled or ContentVisualState.CoolingDown or ContentVisualState.Error => "tint-white--3",
                                        _ => "tint-white"
                                    }
                                },
                                spriteAddress: Props.spriteAddress)
                            : Icon.Create(className: visualState == ContentVisualState.Error ? "text-white--3" : null, size: 4, symbol: Props.icon),
                        Props.actionIcon.IsEmpty
                            ? Element.Null
                            : Icon.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "m-1",
                                    "top-0",
                                    "left-0"
                                },
                                size: 1,
                                symbol: Props.actionIcon),
                        Props.count.HasValue && visualState != ContentVisualState.Display
                            ? P.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "m-1",
                                    "bottom-0",
                                    "right-0"
                                },
                                outlineClassName: Props.visualState == VisualState.Disabled
                                    ? "text-fog"
                                    : "text-indigo",
                                showOutline: true,
                                text: $"{Props.count.Value}")
                            : Element.Null,
                        visualState == ContentVisualState.CoolingDown
                            ? P.Create(
                                className: new ClassName
                                {
                                    "absolute-fill",
                                    "text-middle-center",
                                    "text-white",
                                    "text-drop-shadow",
                                    "pointer-ignore"
                                },
                                monospace: true,
                                text: TimeFormat.Short(Props.cooldown))
                            : Element.Null,
                        visualState == ContentVisualState.Error
                            ? Div.Create(
                                className: new ClassName
                                {
                                    "position-absolute",
                                    "top-0",
                                    "right-0",
                                    "m-nh1"
                                },
                                children: SmallBadge.Create(
                                    color: SmallBadge.Color.Red,
                                    icon: Props.error switch
                                    {
                                        ErrorType.NotEnoughStamina => BasicIcons.Stamina
                                    }))
                            : Element.Null
                    }));

            [SapTarget]
            private float GetGlowT() => State.glowT;
        }

        [RishValueType]
        public struct ContentProps
        {
            public bool blockRaycast;
            public VisualState visualState;
            public RishString actionIcon;
            public RishString icon;
            public RishString spriteAddress;
            public bool active;
            public bool ongoing;
            public float cooldown;
            public float globalCooldown;
            public int? count;
            public ErrorType error;
        }

        [RishValueType]
        public struct ContentState
        {
            public float glowT;
        }
    }
}