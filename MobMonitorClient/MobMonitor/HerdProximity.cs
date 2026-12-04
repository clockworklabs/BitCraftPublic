using BitCraft.Spacetime;

namespace BitCraft.MobMonitor
{
    public class HerdProximity
    {
        public ulong entityId;  // for traces
        public FloatHexTile center;
        public float radius;
        public int playerCount;
        public HashSet<ulong> entities = [];
        public float nextSpawn;
        public EnemyType enemyType;
        public bool destroyed;
        public DimensionDescriptionState dimension;
        public int maxPopulation;
        public float roamingDistance;

        public void Add(MobileEntityState mobile)
        {
            if (mobile.Dimension == center.Dimension && (mobile.Dimension != Dimensions.OVERWORLD || mobile.Location.DistanceTo(center) <= radius))
            {
                if (EnemyMobMonitorState.TryGet(mobile.EntityId, out var enemy))
                {
                    entities.Add(mobile.EntityId);
                }
            }
        }

        public void Add(SignedInPlayerState player)
        {
            var mobile = MobileEntityState.Get(player.EntityId).Location;
            if (mobile.Dimension == center.Dimension && (mobile.Dimension != Dimensions.OVERWORLD || mobile.DistanceTo(center) <= radius))
            {
                entities.Add(player.EntityId);
                playerCount += 1;
            }
        }

        public void Remove(ulong entityId)
        {
            entities.Remove(entityId);
        }

        public void Update(MobileEntityState oldValue, MobileEntityState newValue)
        {
            if (newValue.Location.Dimension == center.Dimension && (newValue.Location.Dimension != Dimensions.OVERWORLD || newValue.Location.DistanceTo(center) <= radius))
            {
                if (!entities.Contains(newValue.EntityId))
                {
                    if (SpacetimeRegionService.Conn.Db.SignedInPlayerState.EntityId.Find(newValue.EntityId) != null)
                    {
                        playerCount += 1;
                    }
                    entities.Add(newValue.EntityId);
                }
            }
            else
            {
                if (entities.Contains(newValue.EntityId))
                {
                    entities.Remove(oldValue.EntityId);
                    if (SpacetimeRegionService.Conn.Db.SignedInPlayerState.EntityId.Find(newValue.EntityId) != null)
                    {
                        playerCount -= 1;
                    }

                }
            }
        }

        public void Update(LocationState oldValue, LocationState newValue)
        {
            if (newValue.Dimension == center.Dimension && (newValue.Dimension != Dimensions.OVERWORLD || ((FloatHexTile)newValue.SmallHexTileCoordinates).DistanceTo(center) <= radius))
            {
                entities.Add(newValue.EntityId);
            }
            else
            {
                entities.Remove(oldValue.EntityId);
            }
        }

        public void Add(BuildingState building)
        {
            // TODO: Building distance to center
            var loc = LocationState.Get(building.EntityId);
            if (loc.Dimension == center.Dimension && (loc.Dimension != Dimensions.OVERWORLD || ((FloatHexTile)loc.SmallHexTileCoordinates).DistanceTo(center) <= radius))
            {
                entities.Add(building.EntityId);
            }
        }

        public void Remove(BuildingState building)
        {
            entities.Remove(building.EntityId);
        }

        public void Remove(SignedInPlayerState player)
        {
            entities.Remove(player.EntityId);
            var loc = MobileEntityState.Get(player.EntityId).Location;
            if (loc.Dimension == center.Dimension && loc.DistanceTo(center) <= radius)
            {
                playerCount -= 1;
            }
        }

        private int MaxPopulation(HerdState herd, float avgPopulation, float varPopulation)
        {
            var u1 = 1f - herd.PopulationVariance[0]; //uniform(0,1]
            var u2 = 1f - herd.PopulationVariance[1];
            var randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) *
                         Math.Sin(2.0 * Math.PI * u2); //random normal(0,1)
            var randNormal = (float)(avgPopulation + varPopulation * randStdNormal); //random normal(mean,stdDev^2)
            return Mathf.CeilToInt(randNormal);
        }


        public void UpdateFromStaticData(HerdState herd)
        {
            if (herd.EnemyAiParamsDescId == 0)
            {
                // building mobs have "dummy" herd states
                return;
            }

            var enemyAIParams = SpacetimeRegionService.Conn.Db.EnemyAiParamsDesc.Id.Find(herd.EnemyAiParamsDescId);
            roamingDistance = enemyAIParams.RoamingDistance;
            radius = EnemyDesc.Get(enemyAIParams.EnemyType).MaxDetectRange + roamingDistance;
            enemyType = enemyAIParams.EnemyType;
            maxPopulation = MaxPopulation(herd, enemyAIParams.AvgHerdSize, enemyAIParams.VarHerdSize);
        }

        public HerdProximity(HerdState herd)
        {
            var coord = (FloatHexTile)LocationState.Get(herd.EntityId).SmallHexTileCoordinates;
            entityId = herd.EntityId;
            center = coord;
            nextSpawn = 0f; // Spawn will happen right away
            dimension = SpacetimeRegionService.Conn.Db.DimensionDescriptionState.DimensionId.Find(coord.Dimension);
            UpdateFromStaticData(herd);

            Log.Info($"Adding Herd {entityId} at {center} with radius of {radius}.");
        }

        public bool IsActiveTimeOfDay()
        {
            var herd = SpacetimeRegionService.Conn.Db.HerdState.EntityId.Find(entityId);
            if (herd == null)
            {
                // Herd was despawned; enemy will remain active until killed.
                return true;
            }

            // Interior mobs (or building mobs) never despawn because of the time of day
            if (dimension.DimensionId != Dimensions.OVERWORLD || herd.EnemyAiParamsDescId == 0)
            {
                return true;
            }

            var enemyParamsId = herd.EnemyAiParamsDescId;
            var param = SpacetimeRegionService.Conn.Db.EnemyAiParamsDesc.Id.Find(enemyParamsId);
            // Check if we are currently within the time cycle of the spawn
            var timeOfDay = DayNightCycle.NormalizedTimeOfDay * 24;
            timeOfDay = timeOfDay + (timeOfDay < param.TimeOfDayStart ? 24f : 0f);  // Outside of starting time can still be inside the day if we cycle through the next day
            var timeOfDayEnd = param.TimeOfDayEnd + (param.TimeOfDayStart >= param.TimeOfDayEnd ? 24f : 0f); // If end time is earlier than start time move the boundary on the next day
            /*
            3-15:  3-<10>-15 => yes
            11-15: 11-<34>-15 => no
            15-3: 15-<34>-27 => no
            15-14: 15-<24>-38 => yes
            0-0: 0-<10>-24 => yes
            11-11: 11-<34>-35 => yes
            */
            return timeOfDay >= param.TimeOfDayStart && timeOfDay <= timeOfDayEnd;
        }

        public bool ReturnToEquilibrium()
        {
            var herd = SpacetimeRegionService.Conn.Db.HerdState.EntityId.Find(entityId);
            if (herd == null || herd.EnemyAiParamsDescId == 0)
            {
                return false;
            }

            if (Time.RealtimeSinceStartup >= nextSpawn)
            {
                // Check time of day and if there is a player in vicinity
                var enemyParamsId = herd.EnemyAiParamsDescId;
                var param = SpacetimeRegionService.Conn.Db.EnemyAiParamsDesc.Id.Find(enemyParamsId);
                if (IsActiveTimeOfDay())
                {
                    bool spawned = false;
                    nextSpawn = Time.RealtimeSinceStartup + param.SpawnFrequencyMinutes * 60;

                    // SpawnFrequencyMinutes 0 herds will attempt to spawn once per boot (whether they spawn or not,
                    // changing the nextSpawn on successful spawn was storing an extra spawn event for when the
                    // herd had an opening). Those herds are likely only used in respawnable Interiors.
                    if (param.SpawnFrequencyMinutes <= 0)
                    {
                        //Those herds don't respawn enemies after the initial burst
                        nextSpawn = float.MaxValue;
                        if (herd.CurrentPopulation > 0)
                        {
                            // Don't spawn extra mobs if at least one is alive.
                            // This leaves the case where an interior herd was completely decimated and the mob manager respawned, but
                            // that would require a schema change and shouldn't happen often in prod.
                            return false;
                        }
                    }

                    // Within available time
                    if (herd.CurrentPopulation < maxPopulation)
                    {
                        var enemy = EnemyDesc.FilterByType(enemyType);
                        var minDistanceFromPlayer = (DayNightCycle.IsDay ? enemy.DaytimeAggroRange : enemy.NighttimeAggroRange) + 5; //Don't spawn aggressive enemies too close to players
                        var ignoreNearbyPlayers = param.Biome == Biome.Dev;
                        var avoidsLight = SpacetimeRegionService.Conn.Db.PathfindingDesc.Id.Find(enemy.PathfindingId).AvoidLight;
                        var requiredSpawns = maxPopulation - herd.CurrentPopulation;

                        for (int j = 0; j < requiredSpawns; j++)
                        {
                            if (herd.IgnoreEagerness || RandomUtil.Range(0f, 1f) < param.SpawnEagerness)
                            {
                                for (int i = 0; i < 100; i++)
                                {
                                    var offset = new HexCoordinates((int)RandomUtil.Range(-roamingDistance, roamingDistance), (int)RandomUtil.Range(-roamingDistance, roamingDistance), center.Dimension);
                                    var spawnPosition = center.ParentSmallTile.Coordinates + offset;

                                    if (spawnPosition.IsCorner())
                                    {
                                        continue;
                                    }

                                    var spawnTile = new SmallHexTile(spawnPosition);
                                    if (TerrainChunks.IsCellSubmerged(spawnTile.ParentLargeTile))
                                    {
                                        continue;
                                    }
                                    if (FootprintTileState.IsHitbox(spawnTile))
                                    {
                                        continue;
                                    }

                                    if (dimension.DimensionId == Dimensions.OVERWORLD)
                                    {
                                        if (!ignoreNearbyPlayers && herd.CrumbTrailEntityId == 0 && AnyPlayersInRadius(spawnTile, minDistanceFromPlayer))
                                        {
                                            // Don't spawn in overworld if there's a player close by, unless it's a prospecting prize (since it won't attack)
                                            continue;
                                        }
                                    }

                                    if (avoidsLight && LightCache.IsTileIlluminated(spawnTile))
                                    {
                                        continue;
                                    }

                                    // Mob Monitor is unaware of claims, therefore that check will be on the server only

                                    Log.Verbose($"Spawning {enemyType}({param.Id}) at {spawnTile}");
                                    SpacetimeRegionService.EnemySpawn(new EnemySpawnRequest
                                    {
                                        Coord = spawnTile,
                                        EnemyType = enemyType,
                                        HerdEntityId = herd.EntityId,
                                    });
                                    Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "EnemySpawn"]).Inc();
                                    spawned = true;
                                    break;
                                }
                            }
                            else
                            {
                                Log.Verbose($"{param.EnemyType}({param.Id}) declined to spawn this tick.");
                            }
                        }
                    }
                    return spawned;
                }
                else
                {
                    // Postpone the spawn by a few seconds (1s / min) so we don't always skip a night-time spawn because its spawn time cycle will always bring it past the night duration
                    nextSpawn = Time.RealtimeSinceStartup + param.SpawnFrequencyMinutes;
                }
            }
            return false;
        }

        public static bool AnyPlayersInRadius(SmallHexTile tile, int radius)
        {
            foreach (var player in SpacetimeRegionService.Conn.Db.SignedInPlayerState.Iter())
            {
                if (!MobileEntityState.TryGet(player.EntityId, out var mes))
                {
                    continue;
                }

                if (mes.Location.ParentSmallTile.DistanceTo(tile) < radius)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

