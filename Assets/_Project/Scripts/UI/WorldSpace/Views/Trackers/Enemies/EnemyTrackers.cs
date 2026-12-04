using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class EnemyTrackers : RishElement<EnemyTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static HashSet<ulong> Enemies { get; } = new();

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
                    SpacetimeService.conn.Db.EnemyState.OnInsert += SappyGroup.EnemyState_OnInsert;
                    SpacetimeService.conn.Db.EnemyState.OnDelete += SappyGroup.EnemyState_OnDelete;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.EnemyState.OnInsert -= SappyGroup.EnemyState_OnInsert;
                    SpacetimeService.conn.Db.EnemyState.OnDelete -= SappyGroup.EnemyState_OnDelete;
                    Enemies.Clear();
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
            foreach (var entityId in Enemies)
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
            foreach (var state in SpacetimeService.conn.Db.EnemyState.Iter())
            {
                Add(state);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, EnemyState>.RowEventHandler))]
        private static void EnemyState_OnInsert(EventContext context, EnemyState row) => Add(row);

        [SapTarget(typeof(RemoteTableHandle<EventContext, EnemyState>.RowEventHandler))]
        private static void EnemyState_OnDelete(EventContext context, EnemyState row) => Remove(row.EntityId);

        private static void Add(EnemyState state)
        {
            if (!EnemyDesc.TryGet(state.EnemyType, out var enemyDesc) || enemyDesc.Behavior != EnemyDesc.BehaviorType.Aggressive)
            {
                return;
            }

            if (Enemies.Add(state.EntityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (Enemies.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }
    }

    [RishValueType]
    public struct EnemyTrackersProps
    {
        public bool showTrackers;
    }
}