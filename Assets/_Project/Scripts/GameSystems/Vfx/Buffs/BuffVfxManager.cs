using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using SpacetimeDB;
using UnityEngine;

namespace BitCraft.VFX
{
    public class BuffVfxManager : MonoBehaviour
    {
        private readonly Dictionary<ulong, EntityBuffVfx> _trackedEntities = new();
        private bool _localPlayerTracked;

        private void Start()
        {
            SpacetimeService.OnConnect += OnConnect;
        }

        private void OnConnect(DbConnection connection, Identity identity, string arg3)
        {
            SpacetimeService.OnConnect -= OnConnect;

            VisibleEntityManager.OnPlayerSpawned += p => StartTrackingEntity(p.EntityId, p.gameObject);
            VisibleEntityManager.OnEnemySpawned += e => StartTrackingEntity(e.EntityId, e.gameObject);

            VisibleEntityManager.OnPlayerDespawning += p => StopTrackingEntity(p.EntityId);
            VisibleEntityManager.OnEnemyDespawned += e => StopTrackingEntity(e.EntityId);

            SpacetimeService.conn.Db.ActiveBuffState.OnUpdate += OnBuffsUpdate;
        }

        private void StartTrackingEntity(ulong entityId, GameObject entityGameObject)
        {
            if (_trackedEntities.ContainsKey(entityId))
            {
                Log.Verbose($"BuffVfx: Attempting to track the VFX of the same entity twice, with ID {entityId}");
                return;
            }

            var vfx = new EntityBuffVfx(entityId, entityGameObject);
            _trackedEntities.Add(entityId, vfx);
        }

        private void StopTrackingEntity(ulong entityId)
        {
            if (!_trackedEntities.Remove(entityId, out var vfx))
            {
                Log.Verbose($"BuffVfx: Attempted to untrack the VFX of an entity that was never tracked, with ID {entityId}");
                return;
            }

            vfx.ClearVfx();
        }

        private void OnBuffsUpdate(EventContext dbEvent, ActiveBuffState oldValue, ActiveBuffState newValue)
        {
            var entityId = newValue.EntityId;
            if (!_localPlayerTracked && entityId == Player.LocalEntityId)
            {
                StartTrackingEntity(Player.LocalEntityId, Player.Local.gameObject);
                _localPlayerTracked = true;
            }

            if (_trackedEntities.TryGetValue(entityId, out var vfx))
            {
                vfx.UpdateVfx(newValue);
            }
            else
            {
                Log.Verbose($"BuffVfx: Attempted to update vfx of ID {entityId}, but it hasn't been spawned yet.");
            }
        }
    }
}