using System;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class LargeTile : RishElement<LargeTileProps>
    {
        public enum State { Normal, Hovered, Pressed, Disabled }

        protected override Element Render() => AbstractButton.Create(
            action: OnAction,
            isDisabled: Props.disabled,
            normal: Content.Create(state: Props.selected ? State.Pressed : State.Normal, children: Props.children, badge: Props.badge),
            hovered: Content.Create(state: Props.selected ? State.Pressed : State.Hovered, children: Props.children, badge: Props.badge),
            pressed: Content.Create(state: State.Pressed, children: Props.children, badge: Props.badge),
            disabled: Content.Create(state: State.Disabled, children: Props.children, badge: Props.badge));

        // TODO: This should be in a separate file
        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 2,
                className: new ClassName
                {
                    "large-tile",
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
                    "text-azure",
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
                            spriteAddress: "UI/tile-large-background-diamond",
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
                    VStack.Create(
                        gap: 3,
                        className: new ClassName
                        {
                            "px-5",
                            "align-items-center",
                            "themed",
                            Props.state switch
                            {
                                State.Hovered => "text-paper",
                                State.Disabled => "text-azure--3",
                                _ => "text-azure"
                            }
                        },
                        children: Props.children),
                    Props.badge.icon.IsEmpty ? Element.Null : Div.Create(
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
            public State state;
            public Children children;
            public SmallBadgeProps badge;
        }

        private void OnAction() => Props.action?.Invoke();
    }

    [RishValueType]
    public struct LargeTileProps
    {
        public bool disabled;
        public bool selected;

        public Children children;
        public SmallBadgeProps badge;

        [IgnoreComparison]
        public Action action;
    }
}