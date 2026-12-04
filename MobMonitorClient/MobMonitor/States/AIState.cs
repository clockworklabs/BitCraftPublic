using System.Diagnostics;

namespace BitCraft.MobMonitor
{
    internal class AIState
    {
        const int evasionWeight = 1000;
        const int aggressionWeight = 1000000;

        protected StateMachine stateMachine;
        protected EnemyEntity entity;

        public AIState(StateMachine sm)
        {
            entity = sm.entity;
            stateMachine = sm;
        }
               
        private static List<ulong> deletedMobs = new List<ulong>();

        // Updates awareness of all mobs around the entity, usually what it will attack, or what it should avoid.
        // NOTE: There is a case where the player can be literally invisible to the enemy: if the player pushes the mob so far away from its herd
        //   to a point where the player itself is no longer registered to the herd (distance > roaming distance + enemy detection range). However,
        //   if the player attacks (or attacked) the enemy, it will be a registered threat and will still be visible to the enemy.
        //   We will live with that for now. 
        public virtual void ScanSurroundings()
        {
            // Update mob entity awareness
            foreach (var mobEntityId in MobMonitor.GetHerdKnownEntities(entity.herdEntityId))
            {
                if (!MobMonitor.Instance.Mobs.TryGetValue(mobEntityId, out var other) || other.currentHealth <= 0 || other.localTile.Dimension != entity.localTile.Dimension)
                {
                    // Target disappeared, no longer existing
                    deletedMobs.Add(mobEntityId);
                    entity.awareness.Remove(other.entityId);
                    continue;
                }

                // Self-awareness is overrated
                if (mobEntityId == entity.entityId)
                {
                    continue;
                }

                // Only interact with target if within detection range
                var d = entity.distanceTo(other);
                if (d < entity.detectRange && !entity.awareness.ContainsKey(other.entityId))
                {
                    // Mob is now aware of the other. Values will be filled.
                    entity.awareness[other.entityId] = new AwarenessEntry();
                }
            }

            ulong overlapEntity = 0;
            var overlapDistance = float.MaxValue;

            // Update all mobs in entity awareness, including the ones potentially off-herd but still known
            foreach (var (otherEntityId, awareness) in entity.awareness)
            {
                if (!MobMonitor.Instance.Mobs.TryGetValue(otherEntityId, out var other) || other.currentHealth <= 0 || other.localTile.Dimension != entity.localTile.Dimension)
                {
                    // Target disappeared, no longer existing (could be a target outside herd radius but still in the mob's awareness)
                    deletedMobs.Add(otherEntityId);
                    entity.awareness.Remove(otherEntityId);
                    continue;
                }

                var d = entity.distanceTo(other);

                if (other.position.Dimension == Dimensions.OVERWORLD) // Interior mobs never, ever lose a target
                {
                    if (d > entity.detectRange)
                    {
                        // Target is no longer visible. Time to get rid of it.
                        entity.awareness.Remove(other.entityId);
                        continue;
                    }
                }

                // Find closest overlapping entity to move away from it
                if (other.position == other.destination && entity.position == entity.destination && d < entity.radius)
                {
                    if (entity.targetEntityId == other.entityId || (entity.targetEntityId != 0 && overlapEntity != entity.targetEntityId && d < overlapDistance))
                    {
                        overlapDistance = d;
                        overlapEntity = other.entityId;
                    }
                }

                // Update awareness score
                var currentScore = entity.GetAttackingWeight(other, (float)entity.detectRange - d) * (d < entity.aggroRange ? aggressionWeight : 1f);
                if (currentScore < 0 && entity.localTile.Dimension != Dimensions.OVERWORLD)
                {
                    // In interiors, even if the distance is greater than detection range, we still consider this target.
                    currentScore = 1;
                }
                awareness.canBeAttacked = currentScore > 0;

                if (awareness.canBeAttacked)
                {
                    if (LightCache.IsTileIlluminated(other.position.ParentSmallTile) ||
                        MobMonitor.IsImmuneToAggro(other.entityId))
                    {
                        currentScore = 0;
                    }

                    // Prize monsters can only attack players contributing to the crumb trail
                    var contributionLock = SpacetimeRegionService.Conn.Db.CrumbTrailContributionLockState.EntityId.Find(entity.entityId);
                    if (contributionLock != null)
                    {
                        var prospecting = SpacetimeRegionService.Conn.Db.ProspectingState.EntityId.Find(other.entityId);
                        if (prospecting == null || prospecting.CrumbTrailEntityId != contributionLock.CrumbTrailEntityId)
                        {
                            currentScore = 0;
                        }
                    }

                    // A monster under combat immunity timer cannot engage
                    if (entity.combatImmunityEndTimestamp > Time.RealtimeSinceStartup)
                    {
                        currentScore = 0;
                    }

                    // This entity can be attacked. Check if it's either in range or reachable.
                    if (currentScore > 0f)
                    {
                        var radiusToRadius = other.radius + entity.radius;
                        if (entity.distanceTo(other) <= radiusToRadius)
                        {
                            // Threat is reachable
                            awareness.reachable = true;
                        }
                        else
                        {
                            if (awareness.nextReachableScan < Time.RealtimeSinceStartup)
                            {
                                // Scan to see if target can still be reached
                                // Cache the resulting path for the enemy
                                awareness.reachable = entity.PathTo(other.localTile, (int)(other.radius + entity.radius), true).FoundPathToTarget;
                                awareness.nextReachableScan = Time.RealtimeSinceStartup + 1f;
                            }
                        }
                    }

                    if (!awareness.reachable)
                    {
                        currentScore = 0;
                    }
                }

                if (currentScore == 0f)
                {
                    // Evading is only happening if there is no attack ongoing and the entity close by is non attackable
                    currentScore = entity.GetEvasionWeight(other, (float)entity.detectRange - d) * (d < entity.aggroRange ? evasionWeight : 1f);
                }
                awareness.interestScore = currentScore;
            }

            // Delete all herd references to mobs no longer alive
            if (deletedMobs.Count > 0)
            {
                var herd = MobMonitor.Instance.Herds[entity.herdEntityId];
                foreach (var mobEntityId in deletedMobs)
                {
                    herd.entities.Remove(mobEntityId);
                }
                deletedMobs.Clear();
            }

            if (overlapEntity != 0)
            {
                HandleOverlap(overlapEntity, overlapDistance);
            }
        }

        public virtual void HandleOverlap(ulong overlapEntityId, float distance)
        {
            // Most of the time acting again will result in a move and solve the overlap
            MobMonitor.TrackingLog(entity.entityId, $"overlaps {overlapEntityId} and will act again.");
            entity.nextActionTimestamp = 0;
        }

        public virtual (Transition?, float?) Tick(bool act)
        {
            return (null, null);
        }

        public virtual void OnEnter()
        {
            MobMonitor.TrackingLog(entity.entityId, $"Changing State => {GetType()}");
        }

        public virtual void OnLeave()
        {
        }

        public bool IsMovingOutOfLights => entity.AvoidsLight() && LightCache.IsTileIlluminated(entity.position.ParentSmallTile);

        protected bool Threatened => entity.awareness.Where(a => a.Value.threat > 0).Count() > 0;
    }
}
