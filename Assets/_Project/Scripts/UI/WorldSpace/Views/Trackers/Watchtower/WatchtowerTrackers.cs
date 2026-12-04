using System;
using System.Collections.Generic;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class WatchtowerTrackers : RishElement<WatchtowerTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static ulong PlayerEmpireEntityId { get; set; }
        private static HashSet<ulong> Watchtowers { get; } = new();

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
                    Setup(Global.EmpirePlayerDataState.Get(Player.LocalEntityId));
                    SpacetimeService.global.Db.EmpireNodeState.OnInsert += SappyGroup.EmpireNodeState_OnInsert;
                    SpacetimeService.global.Db.EmpireNodeState.OnDelete += SappyGroup.EmpireNodeState_OnDelete;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += SappyGroup.EmpirePlayerData_OnInsert;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += SappyGroup.EmpirePlayerData_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += SappyGroup.EmpirePlayerData_OnDelete;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.global.Db.EmpireNodeState.OnInsert -= SappyGroup.EmpireNodeState_OnInsert;
                    SpacetimeService.global.Db.EmpireNodeState.OnDelete -= SappyGroup.EmpireNodeState_OnDelete;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= SappyGroup.EmpirePlayerData_OnInsert;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= SappyGroup.EmpirePlayerData_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= SappyGroup.EmpirePlayerData_OnDelete;
                    Watchtowers.Clear();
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
            foreach (var entityId in Watchtowers)
            {
                children.Add(Tracker.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTrackers,
                    playerEmpireEntityId: PlayerEmpireEntityId));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeState>.RowEventHandler))]
        private static void EmpireNodeState_OnInsert(Global.EventContext context, Global.EmpireNodeState row)
        {
            Add(row.EntityId);
        }
        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpireNodeState>.RowEventHandler))]
        private static void EmpireNodeState_OnDelete(Global.EventContext context, Global.EmpireNodeState row)
        {
            Remove(row.EntityId);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
        private static void EmpirePlayerData_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Setup(row);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.UpdateEventHandler))]
        private static void EmpirePlayerData_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId || oldRow.EmpireEntityId == newRow.EmpireEntityId)
            {
                return;
            }

            Setup(newRow);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
        private static void EmpirePlayerData_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Setup(null);
        }

        private static void Setup()
        {
            foreach (var state in SpacetimeService.global.Db.EmpireNodeState.Iter())
            {
                Add(state.EntityId);
            }
        }

        private static void Setup(Global.EmpirePlayerDataState state) => SetPlayerEmpireEntityId(state?.EmpireEntityId ?? 0);

        private static void Add(ulong entityId)
        {
            if (Watchtowers.Add(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (Watchtowers.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void SetPlayerEmpireEntityId(ulong value)
        {
            if (PlayerEmpireEntityId == value) return;
            PlayerEmpireEntityId = value;
            OnDirtyStem.Send();
        }
    }

    [RishValueType]
    public struct WatchtowerTrackersProps
    {
        public bool showTrackers;
    }
}