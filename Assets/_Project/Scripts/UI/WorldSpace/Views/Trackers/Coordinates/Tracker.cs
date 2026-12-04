using Motion;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class CoordinatesTrackers
    {
        public partial class Tracker : RishElement<TrackerProps, TrackerState>, IMountingListener, IPropsListener
        {
            private const float PingTime = 4;

            private CountdownId Countdown { get; set; }

            void IMountingListener.ElementDidMount()
            {
                TrackingState.OnTracking.Add(Sappy.OnTrackingEntityIdUpdate);
            }

            void IMountingListener.ElementWillUnmount()
            {
                TrackingState.OnTracking.Remove(Sappy.OnTrackingEntityIdUpdate);
            }

            void IPropsListener.PropsDidChange()
            {
                var timeLeft = (Props.interactionTime + PingTime) - UnityEngine.Time.time;
                Countdown.Stop();
                var pinging = timeLeft > 0;
                SetPinging(pinging);
                if (pinging)
                {
                    Countdown = DoMotion.Countdown(timeLeft, Sappy.ClearPinging);
                }

                OnTrackingEntityIdUpdate(TrackingState.EntityId);
                OnTrackingCoordinatesUpdate(CoordinatesTrackingState.HexTile);
            }
            void IPropsListener.PropsWillChange()
            {
                Countdown.Stop();
            }

            protected override Element Render()
            {
                if (!State.pinging && !State.tracking) return Element.Null;

                return IconTracker.Create(
                    trackingEntityId: Props.entityId,
                    layer: 3,
                    forceTracking: true,
                    hexTile: Props.hexTile.CenterTile,
                    icon: BasicIcons.Pin,
                    detailedMapZoom: MapZoom.Map | MapZoom.Minimap,
                    menu: WorldSpace.Tracker.SimpleMenu.Create(
                        hexTile: Props.hexTile.CenterTile,
                        customTracking: true,
                        actionLabel: State.tracking ? "Stop Tracking" : "Track",
                        action: Sappy.ToggleTracking),
                    secondary: true);
            }

            [SapTarget]
            private void ToggleTracking()
            {
                if (State.trackingEntityId)
                {
                    TrackingState.Clear();
                }
                else if (State.trackingCoordinates)
                {
                    CoordinatesTrackingState.Clear();
                }
            }

            [SapTarget]
            private void ClearPinging() => SetPinging(false);

            [SapTarget]
            private void OnTrackingEntityIdUpdate(ulong entityId) => SetTrackingEntityId(Props.entityId > 0 && Props.entityId == entityId);
            [SapTarget]
            private void OnTrackingCoordinatesUpdate(LargeHexTile? hexTile) => SetTrackingCoordinates(hexTile.HasValue && hexTile.Value == Props.hexTile);
        }

        [RishValueType]
        public struct TrackerProps
        {
            public ulong entityId;
            public LargeHexTile hexTile;
            public float interactionTime;
        }

        [RishValueType]
        public struct TrackerState
        {
            public bool pinging;
            public bool trackingEntityId;
            public bool trackingCoordinates;

            public bool tracking => trackingEntityId || trackingCoordinates;
        }
    }
}