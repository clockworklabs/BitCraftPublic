using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class MediumTile : RishElement<MediumTileProps>
    {
        public enum TileType { Icon, Number }
        public enum State { Normal, Hovered, Pressed, Disabled }

        protected override Element Render() => AbstractButton.Create(
            action: SappyProps.Action,
            isDisabled: Props.disabled,
            normal: Content.Create(
                boldSquare: Props.boldSquare,
                tileType: Props.type,
                number: Props.number,
                state: Props.selected ? State.Pressed : State.Normal,
                title: Props.title,
                body: Props.body,
                icon: Props.icon,
                badge: Props.badge,
                skipI18N: Props.skipI18N),
            hovered: Content.Create(
                tileType: Props.type,
                number: Props.number,
                state: Props.selected ? State.Pressed : State.Hovered,
                title: Props.title,
                body: Props.body,
                icon: Props.icon,
                badge: Props.badge,
                skipI18N: Props.skipI18N),
            pressed: Content.Create(
                tileType: Props.type,
                number: Props.number,
                state: State.Pressed,
                title: Props.title,
                body: Props.body,
                icon: Props.icon,
                badge: Props.badge,
                skipI18N: Props.skipI18N),
            disabled: Content.Create(
                tileType: Props.type,
                number: Props.number,
                state: State.Disabled,
                title: Props.title,
                body: Props.body,
                icon: Props.icon,
                badge: Props.badge,
                skipI18N: Props.skipI18N));

        // TODO: This should be in a separate file
        private partial class Content : RishElement<ContentProps>
        {
            protected override Element Render() => Square.Create(
                radius: 2,
                className: new ClassName
                {
                    "medium-tile",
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
                                State.Normal => Props.boldSquare ? "tint-azure" : "tint-azure--1",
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
                            spriteAddress: "UI/tile-medium-background-diamond",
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
                        gap: 2,
                        className: new ClassName
                        {
                            "px-2",
                            "align-items-center",
                            "themed",
                            Props.state switch
                            {
                                State.Hovered => "text-paper",
                                State.Disabled => "text-azure--3",
                                _ => "text-azure"
                            }
                        },
                        children: new Children
                        {
                            Props.tileType == TileType.Icon ?
                                Icon.Create(size: 5, symbol: Props.icon) :
                                H1.Create(text: $"{Props.number}"),
                            H6.Create(text: Props.title, skipI18N: Props.skipI18N),
                            P.Create(text: Props.body, skipI18N: Props.skipI18N),
                        }),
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
            public TileType tileType;

            public RishString icon;
            public RishString number;
            public RishString title;
            public RishString body;
            public SmallBadgeProps badge;
            public bool boldSquare;

            public bool skipI18N;
        }
    }

    [RishValueType]
    public struct MediumTileProps
    {
        public bool disabled;
        public bool selected;
        public bool boldSquare;

        public MediumTile.TileType type;

        public RishString icon;
        public RishString number;
        public RishString title;
        public RishString body;
        public SmallBadgeProps badge;
        
        public bool skipI18N;

        [IgnoreComparison]
        public Action action;
    }
}