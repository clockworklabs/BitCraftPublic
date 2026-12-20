using System.Collections.Generic;
using BitCraft.Spacetime;
using Sappy;
using SpacetimeDB;
using static BitCraft.UI.Randy.WorldSpace.CompendiumTrackingState;

namespace BitCraft.UI.Randy.WorldSpace
{
    /// <summary>
    /// Keeps the nearest entity (in the local player's dimension) for every compendium-tracked entry.
    /// Shared by the world-space trackers and the HUD tracking list so the search only runs once.
    /// Elements call <see cref="Subscribe"/> on mount and <see cref="Unsubscribe"/> on unmount.
    /// </summary>
    public static class CompendiumTrackedTargets
    {
        public readonly struct Target
        {
            public readonly ulong EntityId;
            public readonly SmallHexTile HexTile;

            public Target(ulong entityId, SmallHexTile hexTile)
            {
                EntityId = entityId;
                HexTile = hexTile;
            }
        }

        private static SapStem<CompendiumTrackedEntity> OnTargetChangedStem { get; } = new();
        public static SapTargets<CompendiumTrackedEntity> OnTargetChanged => OnTargetChangedStem.Targets;

        private static readonly Dictionary<(EntityType, int), Target> Targets = new();
        private static int _subscriberCount;

        public static bool TryGet(EntityType entityType, int descriptionId, out Target target) =>
            Targets.TryGetValue((entityType, descriptionId), out target);

        public static void Subscribe()
        {
            if (_subscriberCount++ > 0) return;

            CompendiumTrackingState.OnChanged += RefreshAll;
            Player.Local.OnPlayerLargeTileChanged += OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert += ResourceState_OnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete += ResourceState_OnDelete;
            SpacetimeService.conn.Db.BuildingState.OnInsert += BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete += BuildingState_OnDelete;
            SpacetimeService.conn.Db.EnemyState.OnInsert += EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyState.OnDelete += EnemyState_OnDelete;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;

            RefreshAll();
        }

        public static void Unsubscribe()
        {
            if (_subscriberCount == 0 || --_subscriberCount > 0) return;

            CompendiumTrackingState.OnChanged -= RefreshAll;
            Player.Local.OnPlayerLargeTileChanged -= OnPlayerLargeTileChanged;
            SpacetimeService.conn.Db.ResourceState.OnInsert -= ResourceState_OnInsert;
            SpacetimeService.conn.Db.ResourceState.OnDelete -= ResourceState_OnDelete;
            SpacetimeService.conn.Db.BuildingState.OnInsert -= BuildingState_OnInsert;
            SpacetimeService.conn.Db.BuildingState.OnDelete -= BuildingState_OnDelete;
            SpacetimeService.conn.Db.EnemyState.OnInsert -= EnemyState_OnInsert;
            SpacetimeService.conn.Db.EnemyState.OnDelete -= EnemyState_OnDelete;
            SpacetimeService.conn.Db.MobileEntityState.OnUpdate -= MobileEntityState_OnUpdate;

            Targets.Clear();
        }

        private static void RefreshAll()
        {
            var tracked = new HashSet<(EntityType, int)>();
            foreach (var entity in GetTrackedEntities())
            {
                tracked.Add((entity.EntityType, entity.DescriptionId));
                Refresh(entity.EntityType, entity.DescriptionId);
            }

            var untracked = new List<(EntityType, int)>();
            foreach (var key in Targets.Keys)
            {
                if (!tracked.Contains(key)) untracked.Add(key);
            }

            foreach (var key in untracked)
            {
                Targets.Remove(key);
                OnTargetChangedStem.Send(new CompendiumTrackedEntity(key.Item1, key.Item2));
            }
        }

        private static void Refresh(EntityType entityType, int descriptionId)
        {
            var key = (entityType, descriptionId);
            var hadTarget = Targets.TryGetValue(key, out var previous);

            if (TryFindNearest(entityType, descriptionId, out var entityId, out var hexTile))
            {
                if (hadTarget && previous.EntityId == entityId && previous.HexTile.Equals(hexTile)) return;

                Targets[key] = new Target(entityId, hexTile);
            }
            else
            {
                if (!Targets.Remove(key)) return;
            }

            OnTargetChangedStem.Send(new CompendiumTrackedEntity(entityType, descriptionId));
        }

        private static void RefreshIfTracked(EntityType entityType, int descriptionId)
        {
            if (IsTracking(entityType, descriptionId)) Refresh(entityType, descriptionId);
        }

        private static void RefreshIfTarget(EntityType entityType, ulong entityId)
        {
            foreach (var pair in Targets)
            {
                if (pair.Key.Item1 != entityType || pair.Value.EntityId != entityId) continue;

                Refresh(pair.Key.Item1, pair.Key.Item2);
                return;
            }
        }

        private static void OnPlayerLargeTileChanged(Player player, LargeHexTile previousTile, LargeHexTile newTile) => RefreshAll();

        private static void ResourceState_OnInsert(EventContext context, ResourceState row) => RefreshIfTracked(EntityType.Resource, row.ResourceId);
        private static void ResourceState_OnDelete(EventContext context, ResourceState row) => RefreshIfTarget(EntityType.Resource, row.EntityId);
        private static void BuildingState_OnInsert(EventContext context, BuildingState row) => RefreshIfTracked(EntityType.Building, row.BuildingDescriptionId);
        private static void BuildingState_OnDelete(EventContext context, BuildingState row) => RefreshIfTarget(EntityType.Building, row.EntityId);
        private static void EnemyState_OnInsert(EventContext context, EnemyState row) => RefreshIfTracked(EntityType.Enemy, (int)row.EnemyType);
        private static void EnemyState_OnDelete(EventContext context, EnemyState row) => RefreshIfTarget(EntityType.Enemy, row.EntityId);

        // Enemies move: keep the tracked enemy's tile current without re-running the search.
        private static void MobileEntityState_OnUpdate(EventContext context, MobileEntityState previous, MobileEntityState newValue)
        {
            foreach (var pair in Targets)
            {
                if (pair.Key.Item1 != EntityType.Enemy || pair.Value.EntityId != newValue.EntityId) continue;

                var hexTile = newValue.Location.ParentSmallTile;
                if (pair.Value.HexTile.Equals(hexTile)) return;

                Targets[pair.Key] = new Target(pair.Value.EntityId, hexTile);
                OnTargetChangedStem.Send(new CompendiumTrackedEntity(pair.Key.Item1, pair.Key.Item2));
                return;
            }
        }

        private static bool TryFindNearest(EntityType entityType, int descriptionId, out ulong entityId, out SmallHexTile hexTile)
        {
            entityId = 0;
            hexTile = default;
            if (descriptionId == 0) return false;

            var playerMobileEntity = MobileEntityState.Get(Player.LocalEntityId);
            if (playerMobileEntity == null) return false;

            var playerLocation = playerMobileEntity.Location;
            var playerDimension = playerLocation.Dimension;
            var playerCoordinates = playerLocation.ParentSmallTile;
            var nearestDistance = int.MaxValue;

            void Consider(ulong candidateId, SmallHexTile candidateTile, ref ulong nearestId, ref SmallHexTile nearestTile)
            {
                var distance = playerCoordinates.DistanceTo(candidateTile);
                if (distance >= nearestDistance) return;

                nearestId = candidateId;
                nearestDistance = distance;
                nearestTile = candidateTile;
            }

            switch (entityType)
            {
                case EntityType.Resource:
                    foreach (var resource in SpacetimeService.conn.Db.ResourceState.ResourceId.Filter(descriptionId))
                    {
                        if (!LocationState.TryGet(resource.EntityId, out var location) || location.Dimension != playerDimension) continue;

                        Consider(resource.EntityId, location.SmallHexTileCoordinates, ref entityId, ref hexTile);
                    }
                    break;
                case EntityType.Building:
                    foreach (var building in SpacetimeService.conn.Db.BuildingState.BuildingDescriptionId.Filter(descriptionId))
                    {
                        if (!LocationState.TryGet(building.EntityId, out var location) || location.Dimension != playerDimension) continue;

                        Consider(building.EntityId, location.SmallHexTileCoordinates, ref entityId, ref hexTile);
                    }
                    break;
                case EntityType.Enemy:
                    var enemyType = (EnemyType)descriptionId;
                    foreach (var enemy in SpacetimeService.conn.Db.EnemyState.Iter())
                    {
                        if (enemy.EnemyType != enemyType) continue;

                        var mobileEntityState = SpacetimeService.conn.Db.MobileEntityState.EntityId.Find(enemy.EntityId);
                        if (mobileEntityState == null || mobileEntityState.Dimension != playerDimension) continue;

                        Consider(enemy.EntityId, mobileEntityState.Location.ParentSmallTile, ref entityId, ref hexTile);
                    }
                    break;
            }

            return entityId != 0;
        }
    }
}