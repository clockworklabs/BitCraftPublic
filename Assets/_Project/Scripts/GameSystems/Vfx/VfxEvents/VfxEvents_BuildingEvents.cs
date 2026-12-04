using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.VFX
{
    public static partial class VfxEvents
    {
        public enum BuildingEventType
        {
            Spawned,
            Moved,
            Destroyed,
        }

        public struct BuildingEventKey
        {
            public ulong EntityId;
        }

        public struct BuildingEventArgs
        {
            public BuildingEventType EventType;
            public Vector3 PreMovePos;
        }

        public static readonly SubscriptionDictionary<BuildingEventKey, BuildingEventArgs> OnBuildingEvent = new();

        // Spawn events raised before anything was listening (entity id -> time raised). The spawn event is raised one frame after the
        // building is instantiated, but depending on script execution order that can still be before its VFXSources ran Start and
        // subscribed. Listeners that subscribe shortly after can still pick the spawn up through WasJustSpawned.
        private static readonly Dictionary<ulong, float> UnheardSpawns = new();
        private const float UnheardSpawnWindow = 0.5f;

        public static void RaiseBuildingEvent(ulong entityId, BuildingEventType eventType)
        {
            var key = new BuildingEventKey { EntityId = entityId };
            switch (eventType)
            {
                case BuildingEventType.Spawned when !OnBuildingEvent.HasSubscribers(key):
                    PruneUnheardSpawns();
                    UnheardSpawns[entityId] = Time.unscaledTime;
                    return;
                case BuildingEventType.Destroyed:
                    UnheardSpawns.Remove(entityId);
                    break;
            }
            var args = new BuildingEventArgs() { EventType = eventType };
            OnBuildingEvent.RaiseEvent(key, args);
        }

        /// <summary>
        /// True if the building's spawn event was raised in the last moment, before anything subscribed to it.
        /// </summary>
        public static bool WasJustSpawned(ulong entityId)
        {
            return UnheardSpawns.TryGetValue(entityId, out var time) && Time.unscaledTime - time <= UnheardSpawnWindow;
        }

        private static readonly List<ulong> _expiredSpawns = new();

        private static void PruneUnheardSpawns()
        {
            if (UnheardSpawns.Count < 32)
            {
                return;
            }
            var now = Time.unscaledTime;
            foreach (var (id, time) in UnheardSpawns)
            {
                if (now - time > UnheardSpawnWindow)
                {
                    _expiredSpawns.Add(id);
                }
            }
            foreach (var id in _expiredSpawns)
            {
                UnheardSpawns.Remove(id);
            }
            _expiredSpawns.Clear();
        }

        public static void RaiseBuildingMoveEvent(ulong entityId, Vector3 preMovePos)
        {
            var key = new BuildingEventKey { EntityId = entityId };
            var args = new BuildingEventArgs() { EventType = BuildingEventType.Moved, PreMovePos = preMovePos };
            OnBuildingEvent.RaiseEvent(key, args);
        }
    }
}