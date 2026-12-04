using System.Diagnostics;
using BitCraft.Spacetime;
using MobMonitorClient.MobMonitor;
using SpacetimeDB;

namespace BitCraft.MobMonitor
{
    public enum ScanResult
    {
        None,
        Awareness,
        Evasion,
        Aggression,
    };


    public class MobMonitor
    {
        public HashSet<ulong> EntityTracking = [];

        public Dictionary<ulong, HerdProximity> Herds = [];
        public Dictionary<ulong, MobEntity> Mobs { get; private set; } = [];
        public Dictionary<ulong, float> AggroImmunityTimeout { get; private set; } = [];

        private Dictionary<ulong, StateMachine> StateMachines { get; set; } = [];
        private List<StateMachine> SortedActingMobs { get; set; } = [];

        public Dictionary<int, Dictionary<int, float>> Targeting = [];  // matrix id, matrix id => weight

        public static MobMonitor Instance { get; private set; }

        private List<ulong> herdsToDelete = [];
        private List<ulong> despawningMobs = [];

        public async Task Init()
        {
            Instance = this;
            await MobMonitorInitializer.Init();
        }

        public static void RegisterCallbacks()
        {
            SpacetimeRegionService.Conn.Db.HerdState.OnInsert += Instance.HerdState_OnInsert;
            SpacetimeRegionService.Conn.Db.HerdState.OnBeforeDelete += Instance.HerdState_OnBeforeDelete;
            SpacetimeRegionService.Conn.Db.TargetingMatrixDesc.OnInsert += Instance.TargetingMatrixDesc_OnInsert;
            SpacetimeRegionService.Conn.Db.HealthState.OnUpdate += Instance.HealthState_OnUpdate;
            SpacetimeRegionService.Conn.Db.HealthState.OnInsert += Instance.HealthState_OnInsert;
            RegisterStaticDataCallbacks();
        }


        public static bool IsImmuneToAggro(ulong entityId)
        {
            if (Instance.AggroImmunityTimeout.TryGetValue(entityId, out var timeout))
            {
                return Time.RealtimeSinceStartup < timeout;
            }
            return false;
        }

        public void LateInit()
        {
            foreach (var mobile in SpacetimeRegionService.Conn.Db.MobileEntityState.Iter())
            {
                MobileEntityState_OnInsert(null, mobile);
            }
            foreach (var building in SpacetimeRegionService.Conn.Db.BuildingState.Iter())
            {
                BuildingState_OnInsert(null, building);
            }
            foreach (var player in SpacetimeRegionService.Conn.Db.SignedInPlayerState.Iter())
            {
                SignedInPlayerState_OnInsert(null, player);
            }

            // We use buildings because of it should be added if any of the footprint touches the herd
            // (also, we don't want to add the neutral ruins)
            SpacetimeRegionService.Conn.Db.BuildingState.OnInsert += BuildingState_OnInsert;
            SpacetimeRegionService.Conn.Db.BuildingState.OnBeforeDelete += BuildingState_OnBeforeDelete;
            SpacetimeRegionService.Conn.Db.LocationState.OnUpdate += LocationState_OnUpdate;
            SpacetimeRegionService.Conn.Db.MobileEntityState.OnInsert += MobileEntityState_OnInsert;
            SpacetimeRegionService.Conn.Db.MobileEntityState.OnBeforeDelete += MobileEntityState_OnBeforeDelete;
            SpacetimeRegionService.Conn.Db.MobileEntityState.OnUpdate += MobileEntityState_OnUpdate;
            SpacetimeRegionService.Conn.Db.SignedInPlayerState.OnInsert += SignedInPlayerState_OnInsert;
            SpacetimeRegionService.Conn.Db.SignedInPlayerState.OnBeforeDelete += SignedInPlayerState_OnBeforeDelete;
            SpacetimeRegionService.Conn.Db.CharacterStatsState.OnUpdate += CharacterStatsState_OnUpdate;
            SpacetimeRegionService.Conn.Db.ThreatState.OnInsert += ThreatState_OnInsert;
            SpacetimeRegionService.Conn.Db.ThreatState.OnUpdate += ThreatState_OnUpdate;
            SpacetimeRegionService.Conn.Db.ThreatState.OnDelete += ThreatState_OnDelete;
            SpacetimeRegionService.Conn.Db.ActiveBuffState.OnInsert += ActiveBuffState_OnInsert;
            SpacetimeRegionService.Conn.Db.ActiveBuffState.OnUpdate += ActiveBuffState_OnUpdate;
            SpacetimeRegionService.Conn.Db.PlayerMoveEvent.OnInsert += OnPlayerMoved;
            SpacetimeRegionService.Conn.Db.EnemyDespawnEvent.OnInsert += EnemyDespawnEvent_OnInsert;
        }

        private void ActiveBuffState_OnInsert(EventContext dbEvent, ActiveBuffState insertedValue)
        {
            var secondsLeft = insertedValue.BuffRemainingTimeByType((int)BuffCategory.InnerLight);
            if (secondsLeft > 0)
            {
                AggroImmunityTimeout[insertedValue.EntityId] = Time.RealtimeSinceStartup + secondsLeft + 1f;  // Add some leeway because UI doesn't always match exact server values
            }
        }

        private void ActiveBuffState_OnUpdate(EventContext dbEvent, ActiveBuffState oldValue, ActiveBuffState newValue)
        {
            var oldSecondsLeft = oldValue.BuffRemainingTimeByType((int)BuffCategory.InnerLight);
            var newSecondsLeft = newValue.BuffRemainingTimeByType((int)BuffCategory.InnerLight);
            if (newSecondsLeft != oldSecondsLeft)
            {
                AggroImmunityTimeout[newValue.EntityId] = Time.RealtimeSinceStartup + newSecondsLeft + (newSecondsLeft > 0 ? 1f : 0f);  // Add some leeway because UI doesn't always match exact server values
            }
        }

        private void ThreatState_OnDelete(EventContext dbEvent, ThreatState deletedValue)
        {
            if (StateMachines.TryGetValue(deletedValue.OwnerEntityId, out var sm))
            {
                if (sm.entity.awareness.TryGetValue(deletedValue.TargetEntityId, out var awareness))
                {
                    Log.Info($"[{deletedValue.OwnerEntityId} => set threat to 0");
                    awareness.threat = 0;
                }
            }
        }

        private void ThreatState_OnUpdate(EventContext dbEvent, ThreatState oldValue, ThreatState newValue)
        {
            if (StateMachines.TryGetValue(newValue.OwnerEntityId, out var sm))
            {
                // Don't add self-awareness, ever.
                if (newValue.TargetEntityId == sm.entity.entityId)
                {
                    return;
                }

                if (sm.entity.awareness.TryGetValue(newValue.TargetEntityId, out var awareness))
                {
                    awareness.threat = newValue.Threat;
                }
                else
                {
                    // other fields will re-update themselves
                    sm.entity.awareness[newValue.TargetEntityId] = new AwarenessEntry
                    {
                        threat = newValue.Threat,
                    };
                }
            }
        }

        private void ThreatState_OnInsert(EventContext dbEvent, ThreatState insertedValue)
        {
            if (StateMachines.TryGetValue(insertedValue.OwnerEntityId, out var sm))
            {
                // Don't add self-awareness, ever.
                if (insertedValue.TargetEntityId == sm.entity.entityId)
                {
                    return;
                }

                if (sm.entity.awareness.TryGetValue(insertedValue.TargetEntityId, out var awareness))
                {
                    awareness.threat = insertedValue.Threat;
                }
                else
                {
                    // other fields will re-update themselves
                    sm.entity.awareness[insertedValue.TargetEntityId] = new AwarenessEntry
                    {
                        threat = insertedValue.Threat,
                    };
                }
            }
        }

        private void CharacterStatsState_OnUpdate(EventContext dbEvent, CharacterStatsState oldValue, CharacterStatsState newValue)
        {
            // TODO: For now we assume players attack level is the same as their defense level. It's only used for threat they generate towards other entities.
            var powerLevel = (int)SpacetimeRegionService.Conn.Db.CharacterStatsState.EntityId.Find(newValue.EntityId).Values[(int)CharacterStatType.DefenseLevel];
            if (Mobs.TryGetValue(newValue.EntityId, out var mob))
            {
                mob.attackLevel = powerLevel;
                mob.defenseLevel = powerLevel;
            }
        }

        // Build up herd proximity dictionary
        private void HerdState_OnInsert(EventContext dbEvent, HerdState insertedValue)
        {
            Herds.Add(insertedValue.EntityId, new HerdProximity(insertedValue));
        }

        private void HerdState_OnBeforeDelete(EventContext dbEvent, HerdState deletedValue)
        {
            // Flag for deleting
            Herds[deletedValue.EntityId].destroyed = true;
        }

        private void HealthState_OnInsert(EventContext dbEvent, HealthState insertedValue)
        {
            if (Mobs.TryGetValue(insertedValue.EntityId, out var mob))
            {
                mob.currentHealth = insertedValue.Health;
            }
        }

        private void HealthState_OnUpdate(EventContext dbEvent, HealthState oldValue, HealthState newValue)
        {
            if (Mobs.TryGetValue(newValue.EntityId, out var mob))
            {
                mob.currentHealth = newValue.Health;

                // Resurrected characters need to be known once again
                if (oldValue.Health <= 0 && newValue.Health > 0)
                {
                    var signedPlayer = SpacetimeRegionService.Conn.Db.SignedInPlayerState.EntityId.Find(newValue.EntityId);
                    if (signedPlayer != null)
                    {
                        foreach (var herd in Herds.Values)
                        {
                            herd.Add(signedPlayer);
                        }
                    }
                }
            }
        }

        // Build up targeting matrix
        private void TargetingMatrixDesc_OnInsert(EventContext dbEvent, TargetingMatrixDesc insertedValue)
        {
            var weights = new Dictionary<int, float>();
            for (int i = 0; i < insertedValue.CategoriesAttacked.Count; i++)
            {
                weights[insertedValue.CategoriesAttacked[i]] = insertedValue.CategoriesWeights[i];
            }
            Targeting[insertedValue.Id] = weights;
        }


        private void BuildingState_OnBeforeDelete(EventContext dbEvent, BuildingState deletedValue)
        {
            foreach (var herd in Herds.Values)
            {
                herd.Remove(deletedValue);
            }
            if (Mobs.Remove(deletedValue.EntityId, out var mob))
            {
                mob?.Destroy();
            }
        }

        private void BuildingState_OnInsert(EventContext dbEvent, BuildingState insertedValue)
        {
            // This is odd, but only player built buildings show in compendium, therefore only those can be tracked and attacked.
            var buildingDesc = SpacetimeRegionService.Conn.Db.BuildingDesc.Id.Find(insertedValue.BuildingDescriptionId);
            if (buildingDesc == null || !buildingDesc.ShowInCompendium)
            {
                return;
            }

            var pos = (FloatHexTile)SpacetimeRegionService.Conn.Db.LocationState.EntityId.Find(insertedValue.EntityId).SmallHexTileCoordinates;
            var mob = new BuildingEntity();
            mob.destination = pos;
            mob.position = pos;
            mob.lastIdlePosition = pos;
            mob.entityId = insertedValue.EntityId;
            mob.targetEntityId = 0;
            mob.targetingMatrixId = 4;  // Building
            mob.currentHealth = HealthState.GetHealth(insertedValue.EntityId);
            mob.entityType = EntityType.Building;
            mob.attackLevel = 0;
            mob.pathfindingId = 0;
            mob.radius = 0.5f;

            mob.UpdateFromStaticData(buildingDesc);

            Mobs.Add(insertedValue.EntityId, mob);

            foreach (var herd in Herds.Values)
            {
                herd.Add(insertedValue);
            }
        }

        private void LocationState_OnUpdate(EventContext dbEvent, LocationState oldValue, LocationState newValue)
        {
            // Update building locations
            if (Mobs.TryGetValue(newValue.EntityId, out var mob))
            {
                mob.position = (FloatHexTile)newValue.SmallHexTileCoordinates;
                foreach (var herd in Herds.Values)
                {
                    herd.Update(oldValue, newValue);
                }
            }
        }


        private void SignedInPlayerState_OnInsert(EventContext dbEvent, SignedInPlayerState insertedValue)
        {
            var characterStats = SpacetimeRegionService.Conn.Db.CharacterStatsState.EntityId.Find(insertedValue.EntityId);

            // TODO: For now we assume players attack level is the same as their defense level. It's only used for threat they generate towards other entities.
            var powerLevel = (int)characterStats.Values[(int)CharacterStatType.DefenseLevel];

            var pos = SpacetimeRegionService.Conn.Db.MobileEntityState.EntityId.Find(insertedValue.EntityId);
            var mob = new PlayerEntity();
            mob.destination = pos.Location;
            mob.position = pos.Location;
            mob.entityId = insertedValue.EntityId;
            mob.targetEntityId = 0;
            mob.targetingMatrixId = 1;  // Player
            mob.entityType = EntityType.Player;
            mob.attackLevel = powerLevel;
            mob.defenseLevel = powerLevel;
            mob.pathfindingId = ParametersDesc.Values.PlayerPathfindingId;
            mob.currentHealth = HealthState.GetHealth(insertedValue.EntityId);
            mob.maxHealth = characterStats.Values[(int)CharacterStatType.MaxHealth];
            mob.radius = 0.5f;
            Mobs.Add(insertedValue.EntityId, mob);

            foreach (var herd in Herds.Values)
            {
                herd.Add(insertedValue);
            }
        }

        private void SignedInPlayerState_OnBeforeDelete(EventContext dbEvent, SignedInPlayerState deletedValue)
        {
            foreach (var herd in Herds.Values)
            {
                herd.Remove(deletedValue);
            }
            if (Mobs.Remove(deletedValue.EntityId, out var mob))
            {
                mob?.Destroy();
            }
        }

        private void MobileEntityState_OnBeforeDelete(EventContext dbEvent, MobileEntityState deletedValue)
        {
            // TODO: We might care about deployables.
            if (EnemyMobMonitorState.Get(deletedValue.EntityId) != null || SpacetimeRegionService.Conn.Db.SignedInPlayerState.EntityId.Find(deletedValue.EntityId) != null)
            {
                // Dead enemies are handled in the EnemyDespawnEvent handler
                if (Mobs.TryGetValue(deletedValue.EntityId, out var mob) && mob is EnemyEntity enemy && enemy.currentHealth <= 0f)
                {
                    return;
                }
                DeleteMob(deletedValue.EntityId);
            }
        }

        private void EnemyDespawnEvent_OnInsert(EventContext _, EnemyDespawnEvent despawnEvent)
        {
            if (!Mobs.TryGetValue(despawnEvent.EntityId, out var mob) || mob is not EnemyEntity enemy)
            {
                return;
            }

            var speed = enemy.CurrentSpeed;
            var location = new FloatHexTile(despawnEvent.Location.X, despawnEvent.Location.Z, despawnEvent.Location.Dimension);
            var destination = new FloatHexTile(despawnEvent.Destination.X, despawnEvent.Destination.Z, despawnEvent.Destination.Dimension);
            var ratio = 1f;
            if (speed > 0f)
            {
                var totalDuration = destination.DistanceTo(location) / speed * 1000; // milliseconds
                ratio = (despawnEvent.DespawnTimestamp - despawnEvent.MovementTimestamp) / totalDuration;
            }

            var deathPos = Vector2.Lerp(location.ToCenterPositionVector2(), destination.ToCenterPositionVector2(), ratio);
            var deathTileOffset = FloatHexTile.FromPosition(deathPos, location.Dimension).ParentSmallTile;
            var lootPos = new SmallHexTileMessage(deathTileOffset.Coordinates.X, deathTileOffset.Coordinates.Z, deathTileOffset.Dimension);

            // Owner is the one who generated the most threat to the creature.
            if (enemy.awareness.Count > 0)
            {
                var highestThreat = enemy.awareness.MaxBy(kvp => kvp.Value.threat);
                if (highestThreat.Value.threat > 0 && Mobs.TryGetValue(highestThreat.Key, out var entity) && entity is PlayerEntity player)
                {
                    SpacetimeRegionService.Conn.Reducers.EnemySpawnLoot(new EnemySpawnLootRequest
                    {
                        EnemyType = (int)despawnEvent.EnemyType,
                        LootCoordinates = lootPos,
                        PlayerEntityId = player.entityId,
                    });
                }
            }

            DeleteMob(despawnEvent.EntityId);
        }

        private void MobileEntityState_OnUpdate(EventContext dbEvent, MobileEntityState oldValue, MobileEntityState newValue)
        {
            var entityId = newValue.EntityId;

            if (Mobs.TryGetValue(entityId, out MobEntity value))
            {
                // Update the enemy/player awareness in every herd
                foreach (var herd in Herds.Values)
                {
                    herd.Update(oldValue, newValue);
                }

                value.destination = newValue.Destination;
                value.position = newValue.Location;
            }
        }

        private void MobileEntityState_OnInsert(EventContext dbEvent, MobileEntityState insertedValue)
        {
            // TODO: We might care about deployables.
            if (EnemyMobMonitorState.TryGet(insertedValue.EntityId, out var enemy))
            {
                if (enemy != null)
                {
                    var pos = insertedValue.Location;
                    // TODO: Enemy archetypes (like Guardian, child, etc.)
                    var mob = new EnemyEntity();
                    mob.destination = pos;
                    mob.position = pos;
                    mob.lastIdlePosition = pos;
                    mob.entityId = enemy.EntityId;
                    mob.targetEntityId = 0;
                    mob.currentHealth = HealthState.GetHealth(insertedValue.EntityId);
                    mob.entityType = EntityType.Enemy;
                    mob.herdEntityId = enemy.HerdEntityId;
                    mob.nextTimestamp = Time.RealtimeSinceStartup;
                    mob.nextActionTimestamp = Time.RealtimeSinceStartup;
                    mob.herdLocation = (FloatHexTile)SmallHexTile.FromOffsetCoordinates(enemy.HerdLocation.X, enemy.HerdLocation.Z, enemy.HerdLocation.Dimension);
                    var combatImmunity = SpacetimeRegionService.Conn.Db.CombatImmunityState.EntityId.Find(insertedValue.EntityId);
                    if (combatImmunity != null)
                    {
                        mob.combatImmunityEndTimestamp = Time.RealtimeSinceStartup + ParametersDesc.Values.ProspectingHerdImmunitySecs;
                    }

                    mob.UpdateFromStaticData(enemy.Description);

                    mob.InitMovement();
                    Mobs.Add(enemy.EntityId, mob);
                    var sm = StateMachine.CreateDefault(mob);
                    StateMachines.Add(enemy.EntityId, sm);
                    AddToActiveMobs(sm);
                }
            }
            else
            {
                return;
            }

            foreach (var herd in Herds.Values)
            {
                herd.Add(insertedValue);
            }
        }

        private void OnPlayerMoved(EventContext _, PlayerMoveEvent moveEvent)
        {
            var actorId = moveEvent.ActorId;
            if (Mobs.TryGetValue(actorId, out var entity))
            {
                ((PlayerEntity)entity).OnPlayerMoved(moveEvent.Request);
            }
        }

        public static bool GetHerd(ulong herdEntityId, out HerdProximity herd)
        {
            return Instance.Herds.TryGetValue(herdEntityId, out herd);
        }

        public static HashSet<ulong> GetHerdKnownEntities(ulong herdEntityId)
        {
            return Instance.Herds[herdEntityId].entities;
        }

        public void RemoveUnaffiliatedMobsOnBoot()
        {
            var orphanMobs = new List<ulong>();
            foreach (var mob in SortedActingMobs)
            {
                if (!Herds.ContainsKey(mob.entity.herdEntityId))
                {
                    // Herd should be in the processing area but it no longer exists. Remove orphan mob.
                    orphanMobs.Add(mob.entity.entityId);
                }
            }
            foreach (var orphanEntityId in orphanMobs)
            {
                Log.Info($"Mob {orphanEntityId} does not have a herd and will be deleted.");
                DeleteMob(orphanEntityId);
                SpacetimeRegionService.EnemyDespawn(orphanEntityId);
                Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "EnemyDespawnFromMobMonitor"]).Inc();
            }
        }

        private void AddToActiveMobs(StateMachine sm)
        {
            // We want to sort the mobs by dimension for interior caching.
            // Doesn't seem to be much reason to sort by chunk.
            var coord = sm.entity.localTile;
            var inserted = false;
            for (int i = 0; i < SortedActingMobs.Count; i++)
            {
                if (coord.Dimension <= SortedActingMobs[i].entity.localTile.Dimension)
                {
                    // Most mobs will be overworld and will be inserted right away
                    SortedActingMobs.Insert(i, sm);
                    inserted = true;
                    break;
                }
            }
            if (!inserted)
            {
                SortedActingMobs.Add(sm);
            }
            sm.entity.ResetMovement();
        }

        private void DeleteMob(ulong entityId)
        {
            foreach (var herd in Herds.Values)
            {
                herd.Remove(entityId);
            }
            if (Mobs.Remove(entityId, out var mob))
            {
                mob?.Destroy();
            }
            if (StateMachines.TryGetValue(entityId, out var sm))
            {
                sm.Destroy();
                StateMachines.Remove(entityId);
            }
            SortedActingMobs.RemoveAll(e => e.entity.entityId == entityId);
        }

        public void Update()
        {
            Time.UpdateCachedValues();
            DayNightCycle.UpdateCachedValues();

            var now = Time.RealtimeSinceStartup;

            var destroyedHerds = new List<ulong>();

            // Handle server spawns
            foreach (var herd in Herds.Values)
            {
                if (herd.nextSpawn < now)
                {
                    // Destroyed herds no longer spawn anything and will be removed once every mob is dead
                    if (herd.destroyed)
                    {
                        if (!StateMachines.Values.Any(m => m.entity.herdEntityId == herd.entityId))
                        {
                            herdsToDelete.Add(herd.entityId);
                        }
                    }
                    else
                    {
                        // Only 1 herd is allowed to spawn per tick per monitor
                        if (herd.ReturnToEquilibrium())
                        {
                            break;
                        }
                    }
                }
            }

            foreach (var sm in SortedActingMobs)
            {
                var herd = Herds[sm.entity.herdEntityId];
                Dimensions.SetCurrentDimension(herd.dimension);
                WorldPathFinder.CacheInterior();

                if (sm.WillDespawn())
                {
                    despawningMobs.Add(sm.entity.entityId);
                }
                else if (sm.entity.currentHealth > 0)
                {
                    sm.Tick();
                }
            }

            // Deleting mobs that despawned because of the time of day
            if (despawningMobs.Count > 0)
            {
                foreach (var entityId in despawningMobs)
                {
                    DeleteMob(entityId);
                    SpacetimeRegionService.EnemyDespawn(entityId);
                    Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "EnemyDespawnFromMobMonitor"]).Inc();
                }
                despawningMobs.Clear();
            }

            // Deleting resource-bound herds that no longer have spawned enemies nor resource
            if (herdsToDelete.Count > 0)
            {
                foreach (var herd in herdsToDelete)
                {
                    Herds.Remove(herd);
                }
                herdsToDelete.Clear();
            }
        }

        public static void ToggleTracking(ulong entityId)
        {
            if (!Instance.Mobs.ContainsKey(entityId))
            {
                Log.Info($"Can't track {entityId} - does not exist");
            }
            else if (!Instance.SortedActingMobs.Any(sm => sm.entity.entityId == entityId))
            {
                Log.Info($"Can't track {entityId} - not handled by this monitor");
            }
            else if (!Instance.StateMachines.ContainsKey(entityId))
            {
                Log.Info($"Can't track {entityId} - not a valid enemy entity");
            }
            else
            {
                TrackingLog(entityId, $"Current State => {Instance.StateMachines[entityId].currentStateType}");
            }
        }

        public static void TrackingLog(ulong entityId, string msg)
        {
            if (Config.TrackedMobs.Contains(entityId))
            {
                Log.Info($"[{entityId}]: {msg}");
            }
        }

        #region StaticDataCallbacks
        static void RegisterStaticDataCallbacks()
        {
            SpacetimeRegionService.Conn.Db.BuildingDesc.OnUpdate += Instance.BuildingDesc_OnUpdate;
            SpacetimeRegionService.Conn.Db.CombatActionDesc.OnUpdate += Instance.CombatActionDescV3_OnUpdate;
            SpacetimeRegionService.Conn.Db.EnemyDesc.OnUpdate += Instance.EnemyDesc_OnUpdate;
            SpacetimeRegionService.Conn.Db.EnemyAiParamsDesc.OnUpdate += Instance.EnemyAiParamsDesc_OnUpdate;
            SpacetimeRegionService.Conn.Db.TargetingMatrixDesc.OnUpdate += Instance.TargetingMatrixDesc_OnUpdate;
        }

        private void TargetingMatrixDesc_OnUpdate(EventContext dbEvent, TargetingMatrixDesc oldValue, TargetingMatrixDesc newValue)
        {
            TargetingMatrixDesc_OnInsert(dbEvent, newValue);
        }

        private void EnemyAiParamsDesc_OnUpdate(EventContext dbEvent, EnemyAiParamsDesc oldValue, EnemyAiParamsDesc newValue)
        {
            foreach (var herd in Herds.Values)
            {
                herd.UpdateFromStaticData(SpacetimeRegionService.Conn.Db.HerdState.EntityId.Find(herd.entityId));
            }
        }

        private void EnemyDesc_OnUpdate(EventContext dbEvent, EnemyDesc oldValue, EnemyDesc newValue)
        {
            foreach (var sm in StateMachines.Values)
            {
                var enemyState = SpacetimeRegionService.Conn.Db.EnemyState.EntityId.Find(sm.entity.entityId);
                if (enemyState != null && (int)enemyState.EnemyType == newValue.EnemyType)
                {
                    sm.entity.UpdateFromStaticData(newValue);
                }
            }
        }

        private void CombatActionDescV3_OnUpdate(EventContext dbEvent, CombatActionDesc oldValue, CombatActionDesc newValue)
        {
            foreach (var sm in StateMachines.Values)
            {
                sm.entity.UpdateFromStaticData(SpacetimeRegionService.Conn.Db.EnemyMobMonitorState.EntityId.Find(sm.entity.entityId).Description);
            }
        }

        private void BuildingDesc_OnUpdate(EventContext dbEvent, BuildingDesc oldValue, BuildingDesc newValue)
        {
            foreach (var mob in Mobs.Values)
            {
                if (mob is BuildingEntity)
                {
                    (mob as BuildingEntity).UpdateFromStaticData(newValue);
                }
            }
        }

        #endregion
    }
}
