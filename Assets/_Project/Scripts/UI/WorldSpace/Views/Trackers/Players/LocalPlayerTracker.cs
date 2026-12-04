using lisandroct.Core.Utils;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlayerTrackers
    {
        public partial class LocalPlayerTracker : RishElement<LocalPlayerTrackerProps, LocalPlayerTrackerState>, IMountingListener
        {
            private Transform PlayerTransform { get; set; }

            void IMountingListener.ElementDidMount()
            {
                PlayerTransform = Player.Local.transform;

                Player.Local.PlayerMoved.Add(Sappy.OnPlayerMove);
                OnPlayerMove();
            }
            void IMountingListener.ElementWillUnmount()
            {
                Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMove);
            }

            protected override Element Render()
            {
                if (!Props.show) return Element.Null;

                var offset = State.worldPosition - State.hexTile.ToCenterPositionVector2();

                return Tracker.Create(
                    layer: 10000,
                    hexTile: State.hexTile,
                    offset: offset.sX0Y(),
                    detailed: Tracker.Centered(
                        zoom: MapZoom.MidClose.To(MapZoom.VeryClose),
                        normal: LocalPlayerDetailedContent.Create(rotation: (Props.rotation ?? 0) + State.rotation)),
                    mini: Tracker.Centered(
                        zoom: MapZoom.MidFar.To(MapZoom.Mid) | MapZoom.Minimap,
                        normal: LocalPlayerMiniContent.Create(mapRotation: Props.rotation, playerRotation: State.rotation)),
                    offScreenIcon: BasicIcons.Player,
                    forceTracking: true,
                    discreteTracking: true);
            }

            [SapTarget]
            private void OnPlayerMove()
            {
                var worldPosition = PlayerTransform.position.sXZ();
                var hexTile = SmallHexTile.FromPosition(worldPosition, 1);

                SetWorldPosition(worldPosition);
                SetHexTile(hexTile);

                var rotation = Vector2.SignedAngle(Vector2.up, PlayerTransform.forward.sXZ());

                SetRotation(rotation);
            }
        }

        [RishValueType]
        public struct LocalPlayerTrackerProps
        {
            public bool show;
            public float? rotation;
        }

        [RishValueType]
        public struct LocalPlayerTrackerState
        {
            public Vector2 worldPosition;
            public SmallHexTile hexTile;
            public float rotation;
        }
    }
}