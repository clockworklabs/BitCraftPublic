using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DungeonTrackers : RishElement<DungeonTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        public struct DungeonInfo
        {
            public SmallHexTile Coord;
            public ulong RespawnTimestamp;
            public bool IsCollapsed;
            public bool IsOccupied;
        }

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

                    foreach (var dungeon in SpacetimeService.conn.Db.DungeonState.Iter())
                    {
                        Add(dungeon);
                    }

                    SpacetimeService.conn.Db.DungeonState.OnInsert += SappyGroup.DungeonState_OnInsert;
                    SpacetimeService.conn.Db.DungeonState.OnDelete += SappyGroup.DungeonState_OnDelete;
                    SpacetimeService.conn.Db.DimensionNetworkState.OnUpdate += SappyGroup.DimensionNetworkState_OnUpdate;
                    SpacetimeService.conn.Db.InteriorPlayerCountState.OnUpdate += SappyGroup.InteriorPlayerCountState_OnUpdate;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.DungeonState.OnInsert -= SappyGroup.DungeonState_OnInsert;
                    SpacetimeService.conn.Db.DungeonState.OnDelete -= SappyGroup.DungeonState_OnDelete;
                    SpacetimeService.conn.Db.DimensionNetworkState.OnUpdate -= SappyGroup.DimensionNetworkState_OnUpdate;
                    SpacetimeService.conn.Db.InteriorPlayerCountState.OnUpdate -= SappyGroup.InteriorPlayerCountState_OnUpdate;
                    Dungeons.Clear();
                }
            }
        }

        private static Dictionary<ulong, DungeonInfo> Dungeons { get; } = new(16);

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
            var children = new Children();
            foreach (var (entityId, info) in Dungeons)
            {
                children.Add(Tracker.Create(
                    key: entityId,
                    entityId: entityId,
                    hexTile: info.Coord,
                    isCollapsed: info.IsCollapsed,
                    isOccupied: !info.IsCollapsed & info.IsOccupied,
                    respawnTimestamp: info.RespawnTimestamp,
                    show: Props.showTrackers));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, DungeonState>.RowEventHandler))]
        private static void DungeonState_OnDelete(EventContext context, DungeonState row)
        {
            Remove(row);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DungeonState>.RowEventHandler))]
        private static void DungeonState_OnInsert(EventContext context, DungeonState row)
        {
            Add(row);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DimensionNetworkState>.UpdateEventHandler))]
        private static void DimensionNetworkState_OnUpdate(EventContext context, DimensionNetworkState oldRow, DimensionNetworkState newRow)
        {
            if (oldRow.IsCollapsed != newRow.IsCollapsed && Dungeons.TryGetValue(newRow.BuildingId, out var info))
            {
                info.IsCollapsed = newRow.IsCollapsed;
                info.RespawnTimestamp = newRow.CollapseRespawnTimestamp;
                Set(newRow.BuildingId, info);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, InteriorPlayerCountState>.UpdateEventHandler))]
        private static void InteriorPlayerCountState_OnUpdate(EventContext context, InteriorPlayerCountState oldRow, InteriorPlayerCountState newRow)
        {
            if (Dungeons.TryGetValue(newRow.EntityId, out var info))
            {
                info.IsOccupied = newRow.PlayerCount > 0;
                Set(newRow.EntityId, info);
            }
        }

        private static void Add(DungeonState dungeon)
        {
            var network = SpacetimeService.conn.Db.DimensionNetworkState.BuildingId.Find(dungeon.EntityId);
            var playerCount = SpacetimeService.conn.Db.InteriorPlayerCountState.EntityId.Find(dungeon.EntityId);
            Set(dungeon.EntityId, new DungeonInfo
            {
                Coord = dungeon.Location.Coordinates,
                RespawnTimestamp = network?.CollapseRespawnTimestamp ?? 0,
                IsCollapsed = network?.IsCollapsed ?? false,
                IsOccupied = playerCount?.PlayerCount > 0,
            });
        }
        private static void Remove(DungeonState dungeon) => Remove(dungeon?.EntityId ?? 0);
        private static void Remove(ulong entityId)
        {
            if (Dungeons.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Set(ulong entityId, DungeonInfo info)
        {
            Dungeons[entityId] = info;
            OnDirtyStem.Send();
        }
    }

    [RishValueType]
    public struct DungeonTrackersProps
    {
        public bool showTrackers;
    }
}