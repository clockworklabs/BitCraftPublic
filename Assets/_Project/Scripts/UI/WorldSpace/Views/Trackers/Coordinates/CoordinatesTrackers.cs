using System;
using System.Collections.Generic;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class CoordinatesTrackers : RishElement<CoordinatesTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static Dictionary<LargeHexTile, CoordinatesData> Coordinates { get; } = new();

        private static int _instancesCount;
        private static int InstancesCount
        {
            get => _instancesCount;
            set
            {
                if (_instancesCount == value) return;

                var subscribed = _instancesCount > 0;

                _instancesCount = value;

                if (value > 0)
                {
                    if (subscribed) return;
                    Hyperlinks.OnCoordinatesInteraction += SappyGroup.OnInteraction;
                    CameraController.Instance.OnMap += SappyGroup.OnMap;
                }
                else
                {
                    if (!subscribed) return;
                    Hyperlinks.OnCoordinatesInteraction -= SappyGroup.OnInteraction;
                    CameraController.Instance.OnMap -= SappyGroup.OnMap;
                    Coordinates.Clear();
                }
            }
        }

        void IMountingListener.ElementDidMount()
        {
            InstancesCount++;
            OnDirty.Add(Sappy.MakeDirty);
        }
        void IMountingListener.ElementWillUnmount()
        {
            OnDirty.Remove(Sappy.MakeDirty);
            InstancesCount--;
        }

        protected override Element Render()
        {
            if (Coordinates.Count <= 0 || !Props.showTrackers) return Element.Null;

            var children = new Children();
            foreach (var (hexTile, data) in Coordinates)
            {
                children.Add(Tracker.Create(
                    key: data.key,
                    entityId: data.entityId,
                    hexTile: hexTile,
                    interactionTime: float.MaxValue)); //Ping forever
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget]
        private static void OnInteraction(LargeHexTile tile, ulong entityId)
        {
            var key = Coordinates.TryGetValue(tile, out var currentData) ? currentData.key : (ulong)Coordinates.Count + 1;
            var data = new CoordinatesData
            {
                key = key,
                entityId = entityId,
            };

            Coordinates[tile] = data;

            OnDirtyStem.Send();
        }

        [SapTarget]
        private static void OnMap(bool showing)
        {
            if (!showing)
            {
                Coordinates.Clear();
                OnDirtyStem.Send();
            }
        }

        private struct CoordinatesData
        {
            public ulong key;
            public ulong entityId;
        }
    }

    [RishValueType]
    public struct CoordinatesTrackersProps
    {
        public bool showTrackers;
    }
}