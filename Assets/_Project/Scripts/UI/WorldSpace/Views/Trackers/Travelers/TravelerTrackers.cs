using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class TravelerTrackers : RishElement<TravelerTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static HashSet<ulong> Travelers { get; } = new();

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
                    SpacetimeService.conn.Db.NpcState.OnInsert += SappyGroup.NpcState_OnInsert;
                    SpacetimeService.conn.Db.NpcState.OnDelete += SappyGroup.NpcState_OnDelete;
                    SpacetimeService.conn.Db.BuildingState.OnInsert += SappyGroup.BuildingState_OnInsert;
                    SpacetimeService.conn.Db.BuildingState.OnDelete += SappyGroup.BuildingState_OnDelete;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.NpcState.OnInsert -= SappyGroup.NpcState_OnInsert;
                    SpacetimeService.conn.Db.NpcState.OnDelete -= SappyGroup.NpcState_OnDelete;
                    SpacetimeService.conn.Db.BuildingState.OnInsert -= SappyGroup.BuildingState_OnInsert;
                    SpacetimeService.conn.Db.BuildingState.OnDelete -= SappyGroup.BuildingState_OnDelete;
                    Travelers.Clear();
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
            var children = new Children();
            foreach (var entityId in Travelers)
            {
                children.Add(Tracker.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTrackers));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        private static void Setup()
        {
            foreach (var state in SpacetimeService.conn.Db.NpcState.Iter())
            {
                Add(state.EntityId);
            }
            foreach (var state in SpacetimeService.conn.Db.BuildingState.Iter())
            {
                BuildingState_OnInsert(null, state);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.RowEventHandler))]
        private static void NpcState_OnInsert(EventContext context, NpcState row) => Add(row.EntityId);

        [SapTarget(typeof(RemoteTableHandle<EventContext, NpcState>.RowEventHandler))]
        private static void NpcState_OnDelete(EventContext context, NpcState row) => Remove(row.EntityId);


        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private static void BuildingState_OnDelete(EventContext context, BuildingState row)
        {
            if (row?.Description?.Id == 1130862882) // Alesi's Hideout
            {
                Remove(row.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, BuildingState>.RowEventHandler))]
        private static void BuildingState_OnInsert(EventContext context, BuildingState row)
        {
            if (row?.Description?.Id == 1130862882) // Alesi's Hideout
            {
                Add(row.EntityId);
            }
        }

        private static void Add(ulong entityId)
        {
            if (Travelers.Add(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (Travelers.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }
    }

    [RishValueType]
    public struct TravelerTrackersProps
    {
        public bool showTrackers;
    }
}