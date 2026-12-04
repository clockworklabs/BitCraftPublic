using System;
using BitCraft.Spacetime;
using Motion;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TravelerTrackers
    {
        public partial class Tracker : RishElement<TravelerTrackerProps, TravelerTrackerState>, IMountingListener, IPropsListener
        {
            private TweenAnimationId<float> TimerId { get; set; }

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate += Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.NpcState.OnUpdate += Sappy.NpcState_OnUpdate;
                SpacetimeService.conn.Db.LocationState.OnUpdate += Sappy.LocationState_OnUpdate;
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= Sappy.MobileEntityState_OnUpdate;
                SpacetimeService.conn.Db.NpcState.OnUpdate -= Sappy.NpcState_OnUpdate;
                SpacetimeService.conn.Db.LocationState.OnUpdate -= Sappy.LocationState_OnUpdate;

                TimerId.Stop();
            }

            void IPropsListener.PropsDidChange()
            {
                Setup(MobileEntityState.Get(Props.entityId));
                Setup(NpcState.Get(Props.entityId));
                Setup(BuildingState.Get(Props.entityId));
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                if (!Props.show) return Element.Null;
                var description = SpacetimeService.conn.Db.NpcDesc.NpcType.Find((int)State.type);
                if (description == null) return Element.Null;

                return CircularTracker.Create(
                    layer: 6,
                    trackingEntityId: Props.entityId,
                    hexTile: State.hexTile,
                    detailedMapZoom: MapZoom.Mid.To(MapZoom.VeryClose) | MapZoom.Minimap,
                    miniMapZoom: MapZoom.MidFar,
                    // infoMapZoom: MapZoom.MaxZoomIn,
                    icon: description.IconAddress,
                    title: description.Name,
                    subtitle: State.secondsLeft > 0 ? TimeFormat.Short(State.secondsLeft) : null);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, MobileEntityState>.UpdateEventHandler))]
            private void MobileEntityState_OnUpdate(EventContext context, MobileEntityState oldRow, MobileEntityState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.UpdateEventHandler))]
            private void LocationState_OnUpdate(EventContext context, LocationState oldRow, LocationState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.UpdateEventHandler))]
            private void NpcState_OnUpdate(EventContext context, NpcState oldRow, NpcState newRow)
            {
                if (newRow.EntityId != Props.entityId) return;

                Setup(newRow);
            }

            private void Setup(MobileEntityState state) => SetHexTile(state?.Location.ParentSmallTile ?? default);
            private void Setup(LocationState state) => SetHexTile(state?.SmallHexTileCoordinates ?? default);

            private void Setup(NpcState state)
            {
                SetType(state?.NpcType ?? NpcType.None);
                SetupTimer(state?.TimeRemainingUntilNextAction ?? 0);
                // SetupTimer(state != null ? (state.NextActionTimestamp - (ulong)ServerTime.CurrentTime) / 1000 : 0);
            }

            // Hack'ish... This is Alesi's Hideout
            private void Setup(BuildingState state)
            {
                if (state != null)
                {
                    if (LocationState.TryGet(state.EntityId, out var location))
                    {
                        SetHexTile(location.SmallHexTileCoordinates);
                        SetType(NpcType.Tamer);
                        SetupTimer(0);
                        //SetupTimer(9999);   // Some value to show the Traveler. Might have to revisit this if they start moving again.
                        // SetupTimer(state != null ? (state.NextActionTimestamp - (ulong)ServerTime.CurrentTime) / 1000 : 0);
                    }
                }
            }

            private void SetupTimer(float seconds)
            {
                SetSecondsLeft(seconds);
                TimerId.Stop();
                TimerId = DoMotion.Tween(Sappy.GetSecondsLeft, SappyState.SetSecondsLeft, 0, seconds, Ease.Linear);
            }

            [SapTarget]
            private float GetSecondsLeft() => State.secondsLeft;
        }

        [RishValueType]
        public struct TravelerTrackerProps
        {
            public ulong entityId;
            public bool show;
        }

        [RishValueType]
        public struct TravelerTrackerState
        {
            public SmallHexTile hexTile;
            public NpcType type;
            public float secondsLeft;
        }
    }
}