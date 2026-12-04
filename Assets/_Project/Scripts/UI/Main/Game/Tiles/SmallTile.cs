using System;
using RishUI;
using Roots;
using UnityEngine;
using UnityEngine.UIElements;
using Image = Roots.Image;

namespace BitCraft.UI.Randy
{
    public partial class SmallTile : RishElement<SmallTileProps>
    {
        public enum State { Normal, Hovered, Pressed, Disabled }

        public SmallTile()
        {
            RegisterCallback<PointerDownEvent>(OnPointerDown);
            RegisterCallback<PointerUpEvent>(OnPointerUp);
        }

        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            isDisabled: Props.disabled,
            normal: Content.Create(
                attributes: Props.attributes,
                state: Props.selected ? State.Pressed : State.Normal,
                icon: Props.icon,
                iconColor: Props.iconColor,
                badge: Props.badge),
            hovered: Content.Create(
                attributes: Props.attributes,
                state: Props.selected ? State.Pressed : State.Hovered,
                icon: Props.icon,
                iconColor: Props.iconColor,
                badge: Props.badge),
            pressed: Content.Create(
                attributes: Props.attributes,
                state: State.Pressed,
                icon: Props.icon,
                iconColor: Props.iconColor,
                badge: Props.badge),
            disabled: Content.Create(
                attributes: Props.attributes,
                state: State.Disabled,
                icon: Props.icon,
                iconColor: Props.iconColor,
                badge: Props.badge));

        private void OnPointerDown(PointerDownEvent evt) => DownAction();
        private void OnPointerUp(PointerUpEvent evt) => UpAction();

        // TODO: This should be in a different file
        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 2,
                attributes: Props.attributes + new ClassName
                {
                    "small-tile",
                    "themed",
                    Props.state switch
                    {
                        State.Hovered => "tint-azure",
                        _ => "tint-white--0"
                    },
                    Props.state switch
                    {
                        State.Hovered => "text-paper",
                        State.Disabled => "text-azure--3",
                        _ => "text-azure"
                    },
                    "justify-content-center",
                    "align-items-center",
                    "pointer-detection"
                },
                children: new Children
                {
                    Square.Create(
                        radius: 2,
                        outline: true,
                        className: new ClassName
                        {
                            "absolute-fill",
                            "themed",
                            Props.state switch
                            {
                                State.Normal => "tint-azure--1",
                                State.Pressed => "tint-azure",
                                _ => "tint-azure--0"
                            }
                        }),
                    Div.Create(
                        className: new ClassName
                        {
                            "absolute-fill",
                            "justify-content-center",
                            "align-items-center"
                        },
                        children: Image.Create(
                            spriteAddress: "UI/tile-small-background-diamond",
                            className: new ClassName
                            {
                                "tile-bg",
                                "themed",
                                Props.state switch
                                {
                                    State.Normal => "tint-white--2",
                                    _ => "tint-white--0"
                                }
                            })),
                    Icon.Create(
                        className: "position-absolute",
                        style: Props.iconColor.HasValue
                            ? new Style
                            {
                                color = Props.iconColor.Value
                            }
                            : default,
                        size: Props.icon.IsBasicIcon() ? 4 : 5,
                        symbol: Props.icon),
                    Props.badge.icon.IsEmpty
                        ? Element.Null
                        : Div.Create(
                            className: new ClassName
                            {
                                "tile-badge",
                                "position-absolute"
                            },
                            children: SmallBadge.Create(props: Props.badge))
                });
        }

        [RishValueType]
        public struct ContentProps
        {
            [Expand]
            public VisualAttributes attributes;
            public State state;
            public RishString icon;
            public Color? iconColor;
            public SmallBadgeProps badge;
        }
    }

    [RishValueType]
    public struct SmallTileProps
    {
        [Expand]
        public VisualAttributes attributes;
        
        public bool disabled;
        public bool selected;

        public RishString icon;
        public Color? iconColor;
        public SmallBadgeProps badge;

        public Action action;
        public Action downAction;
        public Action upAction;
    }
}