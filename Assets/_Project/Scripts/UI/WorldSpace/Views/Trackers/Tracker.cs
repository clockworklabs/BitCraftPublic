using BitCraft.Spacetime;
using lisandroct.Core.Utils;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class Tracker : RishElement<TrackerProps, TrackerState>, IMountingListener, IPropsListener<TrackerProps>
    {
        private MainContext Root { get; set; }

        private static Transform PlayerTransform => Player.Local.transform;
        private static Vector2 PlayerPosition => PlayerTransform.position.sXZ();

        void IMountingListener.ElementDidMount()
        {
            QuestTrackedEntities.OnEntityTrackStart.Add(Sappy.OnQuestTrackingStart);
            QuestTrackedEntities.OnEntityTrackEnd.Add(Sappy.OnQuestTrackingEnd);
            Root = GetFirstAncestorOfType<MainContext>();
            if (Root != null)
            {
                Root.OnMapZoom.Add(Sappy.SetMapZoom);
                SetMapZoom(Root.CurrentMapZoom);
            }

            MinimapRadius.OnValueChanged.Add(Sappy.MinimapRadius_ValueChanged);
        }
        void IMountingListener.ElementWillUnmount()
        {
            QuestTrackedEntities.OnEntityTrackStart.Remove(Sappy.OnQuestTrackingStart);
            QuestTrackedEntities.OnEntityTrackEnd.Remove(Sappy.OnQuestTrackingEnd);

            Root?.OnMapZoom.Remove(Sappy.SetMapZoom);

            SetManualTracking(false);
            SetMapZoom(null);

            MinimapRadius.OnValueChanged.Remove(Sappy.MinimapRadius_ValueChanged);
        }

        void IPropsListener<TrackerProps>.PropsDidChange(TrackerProps? prev)
        {
            if (Props.hideInUnexplored && !State.explored)
            {
                SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate += Sappy.OnExplorationChunksUpdate.Callback;
                SetupExplored(ExplorationChunksStateV2.Get(Player.LocalEntityId));
            }

            if (Props.forceTracking)
            {
                SetManualTracking(true);
            }
            else if (Props.trackable)
            {
                TrackingState.OnTracking.Add(Sappy.SetupTracking);
                SetupTracking(TrackingState.EntityId);
            }

            if (!prev.HasValue && Root == null)
            {
                SetMapZoom(MapZoom.Minimap);
            }

            SetQuestTracking(QuestTrackedEntities.TrackedEntities.ContainsKey(Props.trackingEntityId));
        }
        void IPropsListener<TrackerProps>.PropsWillChange()
        {
            if (Props.hideInUnexplored && !State.explored)
            {
                SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= Sappy.OnExplorationChunksUpdate.Callback;
            }

            if (Props.forceTracking)
            {
                SetManualTracking(false);
            }
            else if (Props.trackable)
            {
                TrackingState.OnTracking.Remove(Sappy.SetupTracking);
            }
        }

        protected override Element Render()
        {
            if ((Props.hideInUnexplored && !State.explored) || (!Props.detailed.IsValid && !Props.mini.IsValid)) return Element.Null;

            var showTrackingMarker = (State.tracking || Props.forceTracking) && !Props.discreteTracking;
            AnchoredElement inScreen, offScreen;
            if (State.mapZoom.HasValue)
            {
                var mapZoom = State.mapZoom.Value;
                var inMinimap = mapZoom == MapZoom.Minimap;

                if (inMinimap && !State.withinMinimapRadius && !State.tracking) return Element.Null;

                TrackerElement tracker;
                if (Props.detailed.IsValid && ((State.tracking && !Props.forceTracking && !inMinimap) || Props.detailed.zoom.Evaluate(mapZoom)))
                {
                    tracker = Props.detailed;
                }
                else if (Props.mini.IsValid && (State.tracking || Props.mini.zoom.Evaluate(mapZoom)))
                {
                    tracker = Props.mini;
                }
                else
                {
                    tracker = default;
                }

                if (tracker.IsValid)
                {
                    RishString title, subtitle;
                    if (inMinimap)
                    {
                        title = default;
                        subtitle = default;
                    }
                    else
                    {
                        title = Props.title;
                        subtitle = Props.subtitle;
                    }

                    if (showTrackingMarker)
                    {
                        tracker.normal = TrackingMarkerIcon.Create(symbol: Props.offScreenIcon, questTracking: State.questTracking);
                        if (tracker.hovered.IsValid)
                            tracker.hovered = TrackingMarkerIcon.Create(
                                symbol: Props.offScreenIcon,
                                questTracking: State.questTracking,
                                state: MapTrackerState.Hovered);
                        if (tracker.pressed.IsValid)
                            tracker.pressed = TrackingMarkerIcon.Create(
                                symbol: Props.offScreenIcon,
                                questTracking: State.questTracking,
                                state: MapTrackerState.Pressed);
                        if (tracker.disabled.IsValid)
                            tracker.disabled = TrackingMarkerIcon.Create(
                                symbol: Props.offScreenIcon,
                                questTracking: State.questTracking,
                                state: MapTrackerState.Disabled);
                    }

                    var menu = !inMinimap && State.questTracking
                        ? QuestTrackerMenu.Create(targetEntityId: Props.trackingEntityId)
                        : Props.menu;
                    var content = Content.Create(
                        mapZoom: mapZoom,
                        hexTile: Props.hexTile,
                        content: tracker,
                        title: title,
                        subtitle: subtitle,
                        disabled: Props.disabled,
                        hoverOverlay: Props.hoverOverlay,
                        menu: menu.IsValid
                            ? menu
                            : SimpleMenu.Create(
                                entityId: Props.trackingEntityId,
                                hexTile: Props.hexTile,
                                title: Props.title,
                                subtitle: Props.subtitle));

                    inScreen = new AnchoredElement
                    {
                        anchor = tracker.anchor,
                        element = TrackingMarker.Create(
                            content: content,
                            questTracking: State.questTracking,
                            showBrackets: !inMinimap && showTrackingMarker)
                    };

                    offScreen = State.tracking
                        ? inMinimap && !showTrackingMarker
                            ? new AnchoredElement
                            {
                                anchor = tracker.anchor,
                                element = Content.Create(content: tracker)
                            }
                            : new AnchoredElement
                            {
                                anchor = Anchor.Centered,
                                element = OffScreenTracker.Create(
                                    icon: Props.offScreenIcon,
                                    questTracking: State.questTracking)
                            }
                        : default;
                }
                else
                {
                    inScreen = default;
                    offScreen = default;
                }
            }
            else if (State.tracking && Props.trackingEntityId > 0 && State.withinMinimapRadius)
            {
                inScreen = Props.detailed.IsValid
                    ? new AnchoredElement
                    {
                        anchor = showTrackingMarker ? Anchor.Bottom : Props.detailed.anchor,
                        element = showTrackingMarker
                            ? TrackingMarker.Create(
                                content: TrackingMarkerIcon.Create(symbol: Props.offScreenIcon, questTracking: State.questTracking),
                                questTracking: State.questTracking,
                                showChevron: true)
                            : Content.Create(content: Props.detailed.normal)
                    }
                    : default;

                offScreen = new AnchoredElement
                {
                    anchor = Anchor.Centered,
                    element = OffScreenTracker.Create(
                        icon: Props.offScreenIcon,
                        questTracking: State.questTracking,
                        showArrow: true)
                };
            }
            else
            {
                inScreen = default;
                offScreen = default;
            }

            if (!inScreen.IsValid && !offScreen.IsValid) return Element.Null;

            return WorldSpaceElement.Create(
                id: Props.trackingEntityId,
                secondary: Props.secondary,
                layer: State.tracking || Props.forceTracking ? uint.MaxValue - 1 : Props.layer,
                hexTile: Props.hexTile,
                offset: Props.offset,
                showInMap: true,
                inScreen: inScreen,
                offScreen: offScreen);
        }

        [SapTarget]
        private void ToggleManualTracking()
        {
            if (State.manualTracking)
            {
                TrackingState.Clear();
            }
            else
            {
                TrackingState.Track(Props.trackingEntityId);
            }
        }

        [SapTarget]
        private void OnQuestTrackingStart(QuestTrackTarget target)
        {
            if (State.questTracking || target.EntityId != Props.trackingEntityId) return;

            SetQuestTracking(true);
        }
        [SapTarget]
        private void OnQuestTrackingEnd(QuestTrackTarget target)
        {
            if (!State.questTracking || target.EntityId != Props.trackingEntityId) return;

            SetQuestTracking(false);
        }

        [SapTarget(typeof(SpacetimeDB.RemoteTableHandle<EventContext, ExplorationChunksStateV2>.UpdateEventHandler))]
        private void OnExplorationChunksUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId) return;

            SetupExplored(newValue);
        }

        private void SetupExplored(ExplorationChunksStateV2 state)
        {
            var chunkCoordinates = Props.hexTile.ChunkCoordinates;
            var explored = state?.IsChunkExplored(chunkCoordinates) ?? false;

            SetExplored(explored);

            if (explored)
            {
                SpacetimeService.conn.Db.ExplorationChunksStateV2.OnUpdate -= Sappy.OnExplorationChunksUpdate.Callback;
            }
        }

        [SapTarget]
        private void SetupTracking(ulong value) => SetManualTracking(value == Props.trackingEntityId);

        private void SetManualTracking(bool value)
        {
            if (Player.Local == null) return;

            if (value)
            {
                Player.Local.PlayerMoved.Add(Sappy.OnTrackingPlayerMovement);
                OnTrackingPlayerMovement();
            }
            else
            {
                Player.Local.PlayerMoved.Remove(Sappy.OnTrackingPlayerMovement);
            }

            RishSetManualTracking(value);
        }

        [SapTarget]
        private void SetMapZoom(int? value)
        {
            if (value != State.mapZoom)
            {
                if (State.mapZoom == MapZoom.Minimap)
                {
                    Player.Local.PlayerMoved.Remove(Sappy.OnMinimapPlayerMovement);
                }
                if (value == MapZoom.Minimap)
                {
                    Player.Local.PlayerMoved.Add(Sappy.OnMinimapPlayerMovement);
                    OnMinimapPlayerMovement();
                }
            }

            RishSetMapZoom(value);
        }

        [SapTarget]
        private void MinimapRadius_ValueChanged(float _) => SetupWithinMinimapRadius();
        [SapTarget]
        private void OnTrackingPlayerMovement() => SetupWithinMinimapRadius();
        [SapTarget]
        private void OnMinimapPlayerMovement() => SetupWithinMinimapRadius();

        private void SetupWithinMinimapRadius()
        {
            var sqrDistance = (PlayerPosition - Props.worldPosition).sqrMagnitude;
            SetWithinMinimapRadius(sqrDistance < MinimapRadius.ValueSquared);
        }

        public static TrackerElement Centered(MapZoom zoom, Element normal) => Centered(zoom, normal, Element.Null, Element.Null, Element.Null);
        public static TrackerElement Centered(MapZoom zoom, Element normal, Element hovered, Element pressed) => Centered(zoom, normal, hovered, pressed, Element.Null);
        public static TrackerElement Centered(MapZoom zoom, Element normal, Element hovered, Element pressed, Element disabled) => TrackerElement.Centered(zoom, normal, hovered, pressed, disabled);

        public static TrackerElement BottomAnchored(MapZoom zoom, Element normal) => BottomAnchored(zoom, normal, Element.Null, Element.Null, Element.Null);
        public static TrackerElement BottomAnchored(MapZoom zoom, Element normal, Element hovered, Element pressed) => BottomAnchored(zoom, normal, hovered, pressed, Element.Null);
        public static TrackerElement BottomAnchored(MapZoom zoom, Element normal, Element hovered, Element pressed, Element disabled) => TrackerElement.BottomAnchored(zoom, normal, hovered, pressed, disabled);
    }

    [RishValueType]
    public struct TrackerElement
    {
        public Anchor anchor;
        public Element normal;
        public Element hovered;
        public Element pressed;
        public Element disabled;
        public MapZoom zoom;

        public bool interactable => normal.IsValid && hovered.IsValid && pressed.IsValid;

        public bool IsValid => normal.IsValid;

        public static TrackerElement Centered(MapZoom zoom, Element normal, Element hovered, Element pressed) => Centered(zoom, normal, hovered, pressed, Element.Null);
        public static TrackerElement Centered(MapZoom zoom, Element normal, Element hovered, Element pressed, Element disabled) => new()
        {
            anchor = Anchor.Centered,
            zoom = zoom,
            normal = normal,
            hovered = hovered,
            pressed = pressed,
            disabled = disabled
        };
        public static TrackerElement BottomAnchored(MapZoom zoom, Element normal, Element hovered, Element pressed) => BottomAnchored(zoom, normal, hovered, pressed, Element.Null);
        public static TrackerElement BottomAnchored(MapZoom zoom, Element normal, Element hovered, Element pressed, Element disabled) => new()
        {
            anchor = Anchor.Bottom,
            zoom = zoom,
            normal = normal,
            hovered = hovered,
            pressed = pressed,
            disabled = disabled
        };

        public static implicit operator TrackerElement(Element element) => new()
        {
            zoom = MapZoom.Map,
            normal = element
        };
    }

    [RishValueType]
    public struct TrackerProps
    {
        public uint layer;
        public ulong trackingEntityId;
        public SmallHexTile hexTile;
        public Vector3 offset;
        public bool hideInUnexplored;
        public TrackerElement mini;
        public TrackerElement detailed;
        public RishString offScreenIcon;
        public RishString title;
        public RishString subtitle;
        public Element hoverOverlay;
        public Element menu;
        public bool disabled;
        public bool forceTracking;
        public bool secondary;
        public bool discreteTracking;

        public bool trackable => !forceTracking && trackingEntityId > 0;
        public Vector2 worldPosition => hexTile.ToCenterPositionVector2() + offset.sXZ();
    }

    [RishValueType]
    public struct TrackerState
    {
        public bool explored;
        public bool manualTracking;
        public bool questTracking;
        public bool withinMinimapRadius;

        public int? mapZoom;

        public bool tracking => manualTracking || questTracking;
    }
}