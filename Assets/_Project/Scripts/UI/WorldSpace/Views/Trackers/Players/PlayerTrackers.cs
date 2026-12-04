using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using SpacetimeDB;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class PlayerTrackers : RishElement<PlayerTrackersProps>, IMountingListener
    {
        private static SapStem OnDirtyStem { get; } = new();
        private static SapTargets OnDirty => OnDirtyStem.Targets;

        private static ulong LocalPlayerEmpireEntityId { get; set; }
        private static HashSet<ulong> Players { get; } = new();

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
                    SpacetimeService.conn.Db.PlayerState.OnInsert += SappyGroup.PlayerState_OnInsert;
                    SpacetimeService.conn.Db.PlayerState.OnDelete += SappyGroup.PlayerState_OnDelete;
                    SpacetimeService.conn.Db.PlayerState.OnUpdate += SappyGroup.PlayerState_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert += SappyGroup.EmpirePlayerDataState_OnInsert;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate += SappyGroup.EmpirePlayerDataState_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete += SappyGroup.EmpirePlayerDataState_OnDelete;
                    Player.VisibilityChanged += SappyGroup.Player_OnVisibilityChanged;
                }
                else
                {
                    if (!subscribed) return;
                    SpacetimeService.conn.Db.PlayerState.OnInsert -= SappyGroup.PlayerState_OnInsert;
                    SpacetimeService.conn.Db.PlayerState.OnDelete -= SappyGroup.PlayerState_OnDelete;
                    SpacetimeService.conn.Db.PlayerState.OnUpdate -= SappyGroup.PlayerState_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnInsert -= SappyGroup.EmpirePlayerDataState_OnInsert;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnUpdate -= SappyGroup.EmpirePlayerDataState_OnUpdate;
                    SpacetimeService.global.Db.EmpirePlayerDataState.OnDelete -= SappyGroup.EmpirePlayerDataState_OnDelete;
                    Player.VisibilityChanged -= SappyGroup.Player_OnVisibilityChanged;
                    LocalPlayerEmpireEntityId = 0;
                    Players.Clear();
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
            var children = new Children
            {
                LocalPlayerTracker.Create(show: Props.showTrackers, rotation: Props.rotation)
            };
            foreach (var entityId in Players)
            {
                children.Add(PlayerTracker.Create(
                    key: entityId,
                    entityId: entityId,
                    show: Props.showTrackers,
                    localPlayerEmpireEntityId: LocalPlayerEmpireEntityId));
            }

            return Div.Create(className: "absolute-fill", children: children);
        }

        [SapTarget]
        private void MakeDirty() => Dirty();

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerState>.RowEventHandler))]
        private static void PlayerState_OnInsert(EventContext context, PlayerState row)
        {
            if (row.SignedIn)
            {
                Add(row.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerState>.UpdateEventHandler))]
        private static void PlayerState_OnUpdate(EventContext context, PlayerState oldRow, PlayerState newRow)
        {
            if (!oldRow.SignedIn && newRow.SignedIn)
            {
                Add(newRow.EntityId);
            }
            else if (oldRow.SignedIn && !newRow.SignedIn)
            {
                Remove(newRow.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<EventContext, PlayerState>.RowEventHandler))]
        private static void PlayerState_OnDelete(EventContext context, PlayerState row)
        {
            if (row.SignedIn)
            {
                Remove(row.EntityId);
            }
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
        private static void EmpirePlayerDataState_OnInsert(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Setup(row);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.UpdateEventHandler))]
        private static void EmpirePlayerDataState_OnUpdate(Global.EventContext context, Global.EmpirePlayerDataState oldRow, Global.EmpirePlayerDataState newRow)
        {
            if (newRow.EntityId != Player.LocalEntityId || oldRow.EmpireEntityId == newRow.EmpireEntityId)
            {
                return;
            }

            Setup(newRow);
        }

        [SapTarget(typeof(RemoteTableHandle<Global.EventContext, Global.EmpirePlayerDataState>.RowEventHandler))]
        private static void EmpirePlayerDataState_OnDelete(Global.EventContext context, Global.EmpirePlayerDataState row)
        {
            if (row.EntityId != Player.LocalEntityId)
            {
                return;
            }

            Setup(null);
        }

        [SapTarget]
        private static void Player_OnVisibilityChanged(Player player, bool isInvisible)
        {
            if (isInvisible)
            {
                Remove(player.EntityId);
                return;
            }

            Add(player.EntityId);
        }

        private static void Setup()
        {
            foreach (var state in SpacetimeService.conn.Db.PlayerState.Iter())
            {
                if (state.SignedIn)
                {
                    Add(state.EntityId);
                }
            }
        }

        private static void Setup(Global.EmpirePlayerDataState state) => SetLocalPlayerEmpireEntityId(state?.EmpireEntityId ?? 0);

        private static void Add(ulong entityId)
        {
            if (entityId != Player.LocalEntityId && !Player.HasActiveInvisibilityCloak(VaultState.Get(entityId)) && Players.Add(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void Remove(ulong entityId)
        {
            if (entityId != Player.LocalEntityId && Players.Remove(entityId))
            {
                OnDirtyStem.Send();
            }
        }

        private static void SetLocalPlayerEmpireEntityId(ulong value)
        {
            if (LocalPlayerEmpireEntityId == value) return;
            LocalPlayerEmpireEntityId = value;
            OnDirtyStem.Send();
        }
    }

    [RishValueType]
    public struct PlayerTrackersProps
    {
        public bool showTrackers;
        public int? rotation;
    }
}