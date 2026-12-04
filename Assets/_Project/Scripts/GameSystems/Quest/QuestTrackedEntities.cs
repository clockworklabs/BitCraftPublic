using System;
using System.Collections.Generic;
using Sappy;

namespace BitCraft
{
    public struct QuestTrackTarget
    {
        public ulong EntityId;
        public string EntityName;
        public SmallHexTile CenterLocation;
        public SmallHexTile LocationOffset;
    }

    public static class QuestTrackedEntities
    {
        private static SapStem<QuestTrackTarget> OnEntityTrackStartStem { get; } = new();
        public static SapTargets<QuestTrackTarget> OnEntityTrackStart => OnEntityTrackStartStem.Targets;
        private static SapStem<QuestTrackTarget> OnEntityTrackEndStem { get; } = new();
        public static SapTargets<QuestTrackTarget> OnEntityTrackEnd => OnEntityTrackEndStem.Targets;

        public static readonly Dictionary<ulong, QuestTrackTarget> TrackedEntities = new();

        public static void AddEntity(QuestTrackTarget target)
        {
            if (target.EntityId == 0)
            {
                return;
            }

            if (TrackedEntities.TryAdd(target.EntityId, target))
            {
                OnEntityTrackStartStem.Send(target);
            }
        }

        public static void RemoveEntity(QuestTrackTarget target)
        {
            if (target.EntityId == 0)
            {
                return;
            }

            if (TrackedEntities.Remove(target.EntityId))
            {
                OnEntityTrackEndStem.Send(target);
            }
        }
    }
}