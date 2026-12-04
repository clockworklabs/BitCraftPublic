using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public static class CompendiumTrackingState
    {
        private const int MaxTrackedEntries = 3;
        private const string EntityTypeKeyPrefix = "CompendiumTrackingEntityType_";
        private const string DescriptionIdKeyPrefix = "CompendiumTrackingDescriptionId_";

        public static event Action OnChanged;

        private static readonly List<TrackedEntry> TrackedEntries = Get();

        public static bool IsTracking(EntityType entityType, int descriptionId) => TrackedEntries.Exists(entry => entry.entityType == entityType && entry.descriptionId == descriptionId);

        public static IEnumerable<int> GetTrackedDescriptionIds(EntityType entityType)
        {
            foreach (var entry in TrackedEntries)
            {
                if (entry.entityType == entityType)
                {
                    yield return entry.descriptionId;
                }
            }
        }

        public static IEnumerable<CompendiumTrackedEntity> GetTrackedEntities()
        {
            foreach (var entry in TrackedEntries)
            {
                yield return new CompendiumTrackedEntity(entry.entityType, entry.descriptionId);
            }
        }

        public static void Track(EntityType entityType, int descriptionId)
        {
            if (descriptionId == 0) return;

            TrackedEntries.RemoveAll(entry => entry.entityType == entityType && entry.descriptionId == descriptionId);
            if (TrackedEntries.Count == MaxTrackedEntries)
            {
                TrackedEntries.RemoveAt(0);
            }

            TrackedEntries.Add(new TrackedEntry(entityType, descriptionId));
            Save();
        }

        public static void Clear(EntityType entityType, int descriptionId)
        {
            if (TrackedEntries.RemoveAll(entry => entry.entityType == entityType && entry.descriptionId == descriptionId) == 0) return;

            Save();
        }

        private static void Save()
        {
            for (var i = 0; i < MaxTrackedEntries; i++)
            {
                var entry = i < TrackedEntries.Count ? TrackedEntries[i] : default;
                PlayerPrefs.SetInt($"{EntityTypeKeyPrefix}{i}", (int)entry.entityType);
                PlayerPrefs.SetInt($"{DescriptionIdKeyPrefix}{i}", entry.descriptionId);
            }

            PlayerPrefs.Save();
            OnChanged?.Invoke();
        }

        private static List<TrackedEntry> Get()
        {
            var entries = new List<TrackedEntry>(MaxTrackedEntries);
            for (var i = 0; i < MaxTrackedEntries; i++)
            {
                var entityType = (EntityType)PlayerPrefs.GetInt($"{EntityTypeKeyPrefix}{i}", 0);
                var descriptionId = PlayerPrefs.GetInt($"{DescriptionIdKeyPrefix}{i}", 0);
                if (entityType is not (EntityType.Resource or EntityType.Enemy or EntityType.Building) || descriptionId == 0) continue;

                entries.Add(new TrackedEntry(entityType, descriptionId));
            }

            return entries;
        }

        private readonly struct TrackedEntry
        {
            public readonly EntityType entityType;
            public readonly int descriptionId;

            public TrackedEntry(EntityType entityType, int descriptionId)
            {
                this.entityType = entityType;
                this.descriptionId = descriptionId;
            }
        }

        public readonly struct CompendiumTrackedEntity
        {
            public readonly EntityType EntityType;
            public readonly int DescriptionId;

            public CompendiumTrackedEntity(EntityType entityType, int descriptionId)
            {
                EntityType = entityType;
                DescriptionId = descriptionId;
            }
        }
    }
}