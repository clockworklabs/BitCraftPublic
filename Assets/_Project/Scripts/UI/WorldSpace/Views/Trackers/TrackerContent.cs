using RishUI;
using RishUI.Events;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker
    {
        public partial class Content : RishElement<ContentProps, ContentState>, IMountingListener
        {
            private TrackersContext Context { get; set; }

            public Content()
            {
                RegisterCallback<HoverStartEvent>(OnHoverStart);
                RegisterCallback<HoverEndEvent>(OnHoverEnd);
            }

            void IMountingListener.ElementDidMount()
            {
                Context = GetFirstAncestorOfType<TrackersContext>();
            }
            void IMountingListener.ElementWillUnmount() { }

            protected override Element Render()
            {
                var interactable = Props.interactable;
                var hasInfo = Props.hasInfo;

                var className = new ClassName
                {
                    interactable || hasInfo
                        ? "pointer-detection"
                        : string.Empty
                };

                var info = Element.Null;
                if (hasInfo && !State.selected && Props.mapZoom.HasValue)
                {
                    var mapZoom = Props.mapZoom.Value;
                    if (mapZoom != MapZoom.Minimap)
                    {
                        if (State.hovered /*|| !Props.infoMapZoom.HasValue || Props.infoMapZoom.Value.Evaluate(mapZoom)*/)
                        {
                            info = VStack.Create(
                                className: new ClassName
                                {
                                    "tracker-hover-content",
                                    "position-absolute",
                                    "left-50",
                                    "translate-x",
                                    "bottom-100",
                                    "mb-1",
                                    "text-white",
                                    "text-drop-shadow",
                                    "align-items-center",
                                    "text-middle-center"
                                },
                                gap: 1,
                                children: new Children
                                {
                                    Props.title.IsEmpty ? Element.Null : H6.Create(text: Props.title),
                                    Props.subtitle.IsEmpty ? Element.Null : P.Create(
                                        className: "text-wrap",
                                        text: Props.subtitle)
                                });
                        }
                    }
                }

                var tracking = Props.tracking
                    ? InScreenTracking.Create(mini: MapZoom.Minimap.Evaluate(Props.mapZoom))
                    : Element.Null;
                var hoverOverlay = State.hovered && Props.hoverOverlay.IsValid
                    ? Props.hoverOverlay
                    : Element.Null;

                var normal = Div.Create(
                    className: className,
                    children: new Children
                    {
                        interactable && State.selected
                            ? Props.pressed
                            : Props.normal,
                        tracking,
                        info,
                        hoverOverlay
                    });

                if (!interactable)
                {
                    return normal;
                }

                var hovered = Div.Create(
                    className: className,
                    children: new Children
                    {
                        Props.hovered,
                        tracking,
                        info,
                        hoverOverlay
                    });

                var pressed = Div.Create(
                    className: className,
                    children: new Children
                    {
                        Props.pressed,
                        tracking,
                        info,
                        hoverOverlay
                    });

                var disabled = Props.content.disabled.IsValid
                    ? Div.Create(
                        className: className,
                        children: new Children
                        {
                            Props.content.disabled,
                            tracking,
                            info,
                            hoverOverlay
                        })
                    : Element.Null;

                return AbstractButton.Create(
                    normal: normal,
                    hovered: hovered,
                    pressed: pressed,
                    disabled: disabled,
                    isDisabled: Props.disabled,
                    buttons: AbstractButton.AllowedButtons.LeftAndRight,
                    action: Sappy.DoAction,
                    rightClickAction: Sappy.DoSecondaryAction);
            }

            [SapTarget]
            private void DoAction() => PlayerActionController.Shared.OnSelectImmediate(PlayerActionController.ActionType.Move, (FloatHexTile)Props.hexTile);

            [SapTarget]
            private void DoSecondaryAction()
            {
                if (Props.menu.IsValid)
                {
                    ToggleMenu();
                }
                else
                {
                    CenterMap();
                }
            }

            private void ToggleMenu()
            {
                if (State.selected)
                {
                    if (Context?.HideMenu(this) ?? false)
                    {
                        SetSelected(false);
                    }
                }
                else if (Context?.ShowMenu(this) ?? false)
                {
                    SetSelected(true);
                }
            }
            private void CenterMap() { }

            private void OnHoverStart(HoverStartEvent evt) => SetHovered(true);

            private void OnHoverEnd(HoverEndEvent evt) => SetHovered(false);

            internal void Hidden()
            {
                SetSelected(false);
            }
        }

        [RishValueType]
        public struct ContentProps
        {
            public int? mapZoom;
            public SmallHexTile hexTile;
            public TrackerElement content;
            public bool disabled;
            public bool tracking;
            // public MapZoom? infoMapZoom;
            public RishString title;
            public RishString subtitle;
            public Element hoverOverlay;
            public Element menu;

            public bool interactable => content.interactable;
            public Element normal => content.normal;
            public Element hovered => content.hovered;
            public Element pressed => content.pressed;

            public bool hasInfo => !title.IsEmpty || !subtitle.IsEmpty;
        }

        [RishValueType]
        public struct ContentState
        {
            public bool hovered;
            public bool selected;
        }
    }
}