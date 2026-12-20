using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlaceablesTrackers : RishElement<PlaceableTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static List<PlaceableData> Placeables { get; } = new();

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

                    Setup();
                    SpacetimeService.conn.Db.PlaceableState.OnInsert += SappyGroup.PlaceableState_OnInsert;
                    SpacetimeService.conn.Db.PlaceableState.OnDelete += SappyGroup.PlaceableState_OnDelete;
                    SpacetimeService.conn.Db.PlaceableState.OnUpdate += SappyGroup.PlaceableState_OnUpdate;
                    SpacetimeService.conn.Db.LocationState.OnInsert += SappyGroup.LocationState_OnInsert;
                    SpacetimeService.conn.Db.LocationState.OnDelete += SappyGroup.LocationState_OnDelete;
                    SpacetimeService.conn.Db.LocationState.OnUpdate += SappyGroup.LocationState_OnUpdate;
                }
                else
                {
                    if (!subscribed) return;

                    SpacetimeService.conn.Db.PlaceableState.OnInsert -= SappyGroup.PlaceableState_OnInsert;
                    SpacetimeService.conn.Db.PlaceableState.OnDelete -= SappyGroup.PlaceableState_OnDelete;
                    SpacetimeService.conn.Db.PlaceableState.OnUpdate -= SappyGroup.PlaceableState_OnUpdate;
                    SpacetimeService.conn.Db.LocationState.OnInsert -= SappyGroup.LocationState_OnInsert;
                    SpacetimeService.conn.Db.LocationState.OnDelete -= SappyGroup.LocationState_OnDelete;
                    SpacetimeService.conn.Db.LocationState.OnUpdate -= SappyGroup.LocationState_OnUpdate;
                    Placeables.Clear();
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
            if (!Props.showTrackers) return Element.Null;

            var children = new Children();
            foreach (var placeable in Placeables)
            {
                children.Add(Tracker.Create(
                    key: placeable.entityId,
                    entityId: placeable.entityId,
                    placeableId: placeable.placeableId,
                    hexTile: placeable.hexTile));
            }

            return Roots.Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.RowEventHandler))]
        private static void PlaceableState_OnInsert(EventContext context, PlaceableState row) => Refresh(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.RowEventHandler))]
        private static void PlaceableState_OnDelete(EventContext context, PlaceableState row) => Remove(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlaceableState>.UpdateEventHandler))]
        private static void PlaceableState_OnUpdate(EventContext context, PlaceableState oldRow, PlaceableState newRow) => Refresh(newRow.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.RowEventHandler))]
        private static void LocationState_OnInsert(EventContext context, LocationState row) => Refresh(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.RowEventHandler))]
        private static void LocationState_OnDelete(EventContext context, LocationState row) => Remove(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, LocationState>.UpdateEventHandler))]
        private static void LocationState_OnUpdate(EventContext context, LocationState oldRow, LocationState newRow) => Refresh(newRow.EntityId);

        private static void Setup()
        {
            Placeables.Clear();

            foreach (var state in SpacetimeService.conn.Db.PlaceableState.Iter())
            {
                AddOrUpdate(state);
            }
        }

        private static void Refresh(ulong entityId)
        {
            if (PlaceableState.TryGet(entityId, out var placeable))
            {
                AddOrUpdate(placeable);
            }
            else
            {
                Remove(entityId);
            }
        }

        private static bool IsVisible(PlaceableState state, out LocationState location)
        {
            location = null;

            var desc = state == null ? null : SpacetimeService.conn.Db.PlaceableDesc.Id.Find(state.PlaceableId);
            if (desc == null)
            {
                return false;
            }

            if (!LocationState.TryGet(state.EntityId, out location))
            {
                return false;
            }

            // Only your own placeables are tracked. VisibleToOthers makes a placeable visible in the world, not tracked.
            return state.OwnerEntityId == Player.LocalEntityId;
        }

        private static int FindIndex(ulong entityId) => Placeables.FindIndex(v => v.entityId == entityId);

        private static void AddOrUpdate(PlaceableState state)
        {
            if (!IsVisible(state, out var location))
            {
                Remove(state?.EntityId ?? 0);
                return;
            }

            var data = new PlaceableData
            {
                entityId = state.EntityId,
                placeableId = state.PlaceableId,
                hexTile = location.SmallHexTileCoordinates
            };

            var index = FindIndex(state.EntityId);
            if (index >= 0)
            {
                if (Placeables[index].placeableId != data.placeableId || Placeables[index].hexTile != data.hexTile)
                {
                    Placeables[index] = data;
                    OnDirtyStem.Send();
                }
            }
            else
            {
                Placeables.Add(data);
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            var index = FindIndex(entityId);
            if (index < 0) return;

            Placeables.RemoveAt(index);
            OnDirtyStem.Send();
        }

        private struct PlaceableData
        {
            public ulong entityId;
            public int placeableId;
            public SmallHexTile hexTile;
        }
    }

    [RishValueType]
    public struct PlaceableTrackersProps
    {
        public bool showTrackers;
    }
}