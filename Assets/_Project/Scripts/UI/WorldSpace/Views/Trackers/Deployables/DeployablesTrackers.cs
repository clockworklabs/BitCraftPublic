using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class DeployablesTrackers : RishElement<DeployableTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static ulong MountEntityId { get; set; }
        private static List<DeployableData> Deployables { get; } = new();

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
                    Setup(MountingState.Get(Player.LocalEntityId));
                    Setup();
                    SpacetimeService.conn.Db.MountingState.OnInsert += SappyGroup.MountingState_OnInsert;
                    SpacetimeService.conn.Db.MountingState.OnDelete += SappyGroup.MountingState_OnDelete;
                    SpacetimeService.conn.Db.MountingState.OnUpdate += SappyGroup.MountingState_OnUpdate;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnInsert += SappyGroup.DeployableCollectibleState_OnInsert;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnDelete += SappyGroup.DeployableCollectibleState_OnDelete;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate += SappyGroup.DeployableCollectibleState_OnUpdate;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.MountingState.OnInsert -= SappyGroup.MountingState_OnInsert;
                    SpacetimeService.conn.Db.MountingState.OnDelete -= SappyGroup.MountingState_OnDelete;
                    SpacetimeService.conn.Db.MountingState.OnUpdate -= SappyGroup.MountingState_OnUpdate;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnInsert -= SappyGroup.DeployableCollectibleState_OnInsert;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnDelete -= SappyGroup.DeployableCollectibleState_OnDelete;
                    SpacetimeService.conn.Db.DeployableCollectibleState.OnUpdate -= SappyGroup.DeployableCollectibleState_OnUpdate;
                    MountEntityId = 0;
                    Deployables.Clear();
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
            foreach (var deployable in Deployables)
            {
                if (deployable.entityId == MountEntityId) continue;

                children.Add(Tracker.Create(
                    key: deployable.entityId,
                    entityId: deployable.entityId,
                    deployableId: deployable.deployableId,
                    hexTile: deployable.hexTile));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableCollectibleState>.RowEventHandler))]
        private static void DeployableCollectibleState_OnInsert(EventContext context, DeployableCollectibleState row)
        {
            if (row.OwnerEntityId != Player.LocalEntityId) return;

            if (IsValid(row))
            {
                Add(row);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableCollectibleState>.RowEventHandler))]
        private static void DeployableCollectibleState_OnDelete(EventContext context, DeployableCollectibleState row)
        {
            if (row.OwnerEntityId != Player.LocalEntityId) return;

            Remove(row);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, DeployableCollectibleState>.UpdateEventHandler))]
        private static void DeployableCollectibleState_OnUpdate(EventContext context, DeployableCollectibleState oldRow, DeployableCollectibleState newRow)
        {
            if (newRow.OwnerEntityId != Player.LocalEntityId) return;

            var oldValid = IsValid(oldRow);
            var newValid = IsValid(newRow);

            if (oldValid && !newValid)
            {
                Remove(newRow);
            }
            else if (newValid)
            {
                Add(newRow);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.RowEventHandler))]
        private static void MountingState_OnInsert(EventContext context, MountingState row)
        {
            if (row.EntityId != Player.LocalEntityId) return;

            Setup(row);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.RowEventHandler))]
        private static void MountingState_OnDelete(EventContext context, MountingState row)
        {
            if (row.EntityId != Player.LocalEntityId) return;

            Setup(null);
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, MountingState>.UpdateEventHandler))]
        private static void MountingState_OnUpdate(EventContext context, MountingState oldRow, MountingState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId) return;

            Setup(newRow);
        }

        private static void Setup()
        {
            Deployables.Clear();

            var all = SpacetimeService.conn.Db.DeployableCollectibleState.OwnerEntityId.Filter(Player.LocalEntityId);
            foreach (var state in all)
            {
                if (IsValid(state))
                {
                    Add(state);
                }
            }
        }

        private static void Setup(MountingState state)
        {
            SetMountEntityId(state?.DeployableEntityId ?? 0);
        }

        private static bool IsValid(DeployableCollectibleState state) =>
            state.OwnerEntityId == Player.LocalEntityId &&
            state.Location != null &&
            SpacetimeService.conn.Db.MountingState.EntityId.Find(state.DeployableEntityId) == null;

        private static int FindIndex(ulong entityId) => Deployables.FindIndex(v => v.entityId == entityId);

        private static void Add(DeployableCollectibleState state)
        {
            var entityId = state.DeployableEntityId;
            var collectibleId = DeployableDesc.GetFromCollectible(state.CollectibleId)?.Id ?? 0;
            var hexTile = state.Location.Coordinates;

            var data = new DeployableData
            {
                entityId = entityId,
                deployableId = collectibleId,
                hexTile = hexTile
            };

            var index = FindIndex(entityId);
            if (index >= 0)
            {
                if (Deployables[index].hexTile != hexTile)
                {
                    Deployables[index] = data;
                    OnDirtyStem.Send();
                }
            }
            else
            {
                Deployables.Add(data);
                OnDirtyStem.Send();
            }
        }

        private static void Remove(DeployableCollectibleState state)
        {
            var index = FindIndex(state.DeployableEntityId);
            if (index < 0) return;
            Deployables.RemoveAt(index);
            OnDirtyStem.Send();
        }

        private static void SetMountEntityId(ulong value)
        {
            if (MountEntityId == value) return;
            MountEntityId = value;
            OnDirtyStem.Send();
        }

        private struct DeployableData
        {
            public ulong entityId;
            public int deployableId;
            public SmallHexTile hexTile;
        }
    }

    [RishValueType]
    public struct DeployableTrackersProps
    {
        public bool showTrackers;
    }
}