using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class QuestTrackers
    {
        public partial class Tracker : RishElement<QuestTrackerProps, QuestTrackerState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate += Sappy.LocationState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.LocationState.OnUpdate -= Sappy.LocationState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(LocationState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => Props.show
                ? IconTracker.Create(
                    layer: 3,
                    trackingEntityId: Props.entityId,
                    forceTracking: true,
                    hexTile: State.hexTile,
                    icon: BasicIcons.Scroll,
                    detailedMapZoom: MapZoom.Map | MapZoom.Minimap,
                    // infoMapZoom: MapZoom.MaxZoomIn,
                    subtitle: Props.entityName,
                    secondary: true)
                : Element.Null;

            [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.UpdateEventHandler))]
            private void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
            {
                if (newValue.EntityId != Props.entityId) return;

                Setup(newValue);
            }

            private void Setup(LocationState state)
            {
                SetHexTile((state?.SmallHexTileCoordinates ?? Props.expectedLocation) + Props.trackerOffset);
            }
        }

        [RishValueType]
        public struct QuestTrackerProps
        {
            public ulong entityId;
            public RishString entityName;
            public SmallHexTile expectedLocation; // If it's not in our local LocationState, use this as a fallback.
            public SmallHexTile trackerOffset; // SmallHexTile offset
            public bool show;
        }

        [RishValueType]
        public struct QuestTrackerState
        {
            public SmallHexTile hexTile;
        }
    }
}