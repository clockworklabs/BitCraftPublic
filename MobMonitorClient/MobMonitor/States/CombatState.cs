using BitCraft.Spacetime;
using SpacetimeDB;
using System.Diagnostics;

namespace BitCraft.MobMonitor
{
    // Combat is a state where the entity is actively chasing a target or acting by its threat table.
    // This will also handle the case where the entity needs to retreat away from threats when it gets hurt.
    internal class CombatState : AIState
    {
        private float nextActionTimestamp;
        private float nextActionSelectionTimestamp;
        private MobEntity previousTarget = null;
        private int nextCombatActionIndex;
        private bool waitOnAttackCallback;
        private float attackCallbackDeadline;

        // The server silently skips an enemy attack (no AttackTimer row) when its checks fail, e.g. target too far.
        // Never wait longer than the lead-in plus this grace period for the timer to resolve.
        private const float ATTACK_CALLBACK_GRACE_SECONDS = 2f;

        public CombatState(StateMachine sm) : base(sm) { }

        public override void OnEnter()
        {
            // All attacks beyond the first one start with their cooldown active
            for (int i = 1; i < entity.actionCooldownTimestamps.Count(); i++)
            {
                entity.actionCooldownTimestamps[i] = Time.RealtimeSinceStartup + entity.actionCooldowns[i];
            }
            PickNextCombatAction();

            // All fellow herd members will become aware of my target of interest
            if (entity.localTile.Dimension != Dimensions.OVERWORLD)
            {
                var targetOfInterest = entity.TargetOfInterest();
                if (targetOfInterest != null)
                {
                    if (MobMonitor.GetHerd(entity.herdEntityId, out var herd))
                    {
                        foreach (var otherEntityId in herd.entities)
                        {
                            var mobEntity = MobMonitor.Instance.Mobs[otherEntityId];
                            if (mobEntity is EnemyEntity)
                            {
                                var enemyEntity = (EnemyEntity)mobEntity;
                                if (enemyEntity.herdEntityId == entity.herdEntityId && !enemyEntity.awareness.ContainsKey(targetOfInterest.entityId))
                                {
                                    enemyEntity.awareness[targetOfInterest.entityId] = new AwarenessEntry() { threat = 1 };
                                }
                            }
                        }
                    }
                }
            }
        }

        public override void OnLeave()
        {
            StopWaitingOnAttackCallback();
        }

        private void StopWaitingOnAttackCallback()
        {
            SpacetimeRegionService.Conn.Db.AttackTimer.OnBeforeDelete -= AttackTimer_OnBeforeDelete;
            waitOnAttackCallback = false;
        }



        private void PickNextCombatAction()
        {
            // Actions are sorted from longest cooldown to shortest cooldown.
            // Pick the longest cooldown available action, or the next available if none are.

            var currentCooldown = 0f;
            nextCombatActionIndex = 0;
            var foundAvailable = false;
            var shortestTimeToActivation = float.MaxValue;

            for (int i = 0; i < entity.actionIds.Length; i++)
            {
                var cooldown = entity.actionCooldowns[i];
                if (Time.RealtimeSinceStartup >= entity.actionCooldownTimestamps[i])
                {
                    if (!foundAvailable || cooldown > currentCooldown)
                    {
                        currentCooldown = cooldown;
                        nextCombatActionIndex = i;
                    }
                    foundAvailable = true;
                }
                else if (!foundAvailable)
                {
                    var timeToActivation = entity.actionCooldownTimestamps[i] - Time.RealtimeSinceStartup;
                    if (timeToActivation < shortestTimeToActivation)
                    {
                        shortestTimeToActivation = timeToActivation;
                        nextCombatActionIndex = i;
                    }
                }
            }

            nextActionSelectionTimestamp = Time.RealtimeSinceStartup + 3f; // for now, attempt a different action each 3 seconds
        }

        private void ClearThreats()
        {
            SpacetimeRegionService.Conn.Reducers.EnemyClearAggro(new EnemyClearAggroRequest
            {
                EntityId = entity.entityId
            });
            Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "EnemyClearAggro"]).Inc();
            MobMonitor.TrackingLog(entity.entityId, "clearing threat table");
        }

        private void UpdateTarget(MobEntity target)
        {
            if (target != previousTarget)
            {
                previousTarget = target;
                entity.targetEntityId = target?.entityId ?? 0;
                SpacetimeRegionService.Conn.Reducers.TargetUpdate(new TargetUpdateRequest() { OwnerEntityId = entity.entityId, GenerateAggro = target != null, TargetEntityId = target?.entityId ?? 0 });
                Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "TargetUpdate"]).Inc();
            }
        }

        public override void HandleOverlap(ulong overlapEntityId, float distance)
        {
            if (entity.IsSliding || entity.maxSpeed == 0)
            {
                return;
            }

            if (MobMonitor.Instance.Mobs.TryGetValue(entity.targetEntityId, out var targetMob))
            {
                var forwardToTarget = (targetMob.localPosition - entity.localPosition).normalized;
                var slideVector = Vector2.zero;

                if (overlapEntityId == entity.targetEntityId)
                {
                    MobMonitor.TrackingLog(entity.entityId, $"overlaps its target {overlapEntityId} in combat and will slide away from it.");
                    slideVector = -forwardToTarget;
                }
                else
                {
                    MobMonitor.TrackingLog(entity.entityId, $"overlaps another entity {overlapEntityId} in combat and will slide right or left.");
                    var cross3d = Vector3.Cross(forwardToTarget, Vector3.up);
                    slideVector = new Vector2(cross3d.x, cross3d.z) * (entity.entityId > overlapEntityId ? 1 : -1);
                }
                var dest = FloatHexTile.FromPosition(entity.localPosition + slideVector * (entity.radius /*- distance*/), entity.position.Dimension);
                entity.StartMove(dest, 5f, 0, true, true);
            }
            else if (MobMonitor.Instance.Mobs.TryGetValue(overlapEntityId, out var overlapMob))
            {
                // Overlapping something but no longer have a target; just move away from the target
                var toOverlapMob = (overlapMob.localPosition - entity.localPosition).normalized;
                MobMonitor.TrackingLog(entity.entityId, $"overlaps {overlapEntityId} in combat but doesn't have a target, so it will slide away from it.");
                var slideVector = -toOverlapMob;
                var dest = FloatHexTile.FromPosition(entity.localPosition + slideVector * (entity.radius /*- distance*/), entity.position.Dimension);
                entity.StartMove(dest, 5f, 0, true, true);
            }
        }


        public override (Transition?, float?) Tick(bool act)
        {
            if (IsMovingOutOfLights)
            {
                return (Transition.AvoidLights, 0f);
            }

            // Find the best
            MobEntity other = entity.TargetOfInterest();

            // Don't do anything until we receive the attack callback
            if (waitOnAttackCallback)
            {
                if (other == null)
                {
                    // attack timer lost somewhere, possibly because of target leaving the zone. Don't wait on this anymore.
                    StopWaitingOnAttackCallback();
                }
                else if (Time.RealtimeSinceStartup >= attackCallbackDeadline)
                {
                    // The server rejected the attack without scheduling an AttackTimer (e.g. target out of range).
                    // Without this the mob stays frozen for as long as anyone holds threat on it.
                    MobMonitor.TrackingLog(entity.entityId, "attack timer never resolved; resuming combat AI");
                    StopWaitingOnAttackCallback();
                }
                else
                {
                    return (null, null);
                }
            }

            // Find the best
            if (other == null)
            {
                // No viable target, do we still have unreachable threatening targets?
                if (entity.awareness.Any(kvp => kvp.Value.threat > 0))
                {
                    var biggestThreatEntityId = entity.awareness.MaxBy(kvp => kvp.Value.threat).Key;
                    other = MobMonitor.Instance.Mobs[biggestThreatEntityId];
                    if (entity.evadingTimestamp < Time.RealtimeSinceStartup)
                    {
                        entity.SetEvadingTimestamp(Time.RealtimeSinceStartup + 5f);
                    }
                }
            }

            if (other == null)
            {
                ClearThreats();
                UpdateTarget(null);
                return (Transition.Idle, null);
            }

            // If on low health, stay away from a dangerous enemy
            // (or if it can't fight back the aggressor)
            if (entity.GetAttackingWeight(other, 1f) == 0f || entity.currentHealth / entity.maxHealth < entity.deaggroHealthThreshold)
            {
                entity.MoveAwayFromTarget(other);
                return (null, Time.RealtimeSinceStartup + RandomUtil.Range(1f, 1.5f));
            }

            // Periodically refresh actions so the mob can attempt a long-range action when unable to reach a target
            if (Time.RealtimeSinceStartup > nextActionSelectionTimestamp)
            {
                PickNextCombatAction();
            }

            if (entity.selfTargetActions.Length == 0)
            {
                // This entity has no action
                return (null, null);
            }

            var distance = entity.distanceTo(other) - 0.5f - entity.radius;

            var inAttackRange = entity.selfTargetActions[nextCombatActionIndex] || distance < entity.attackRanges[nextCombatActionIndex];
            if (inAttackRange && previousTarget != other)
            {
                UpdateTarget(other);
            }

            if (distance <= 1f)
            {
                entity.StopMove();
            }

            // Attack (out of order) if not under ACTION cooldown.
            if (Time.RealtimeSinceStartup >= nextActionTimestamp && Time.RealtimeSinceStartup >= entity.actionCooldownTimestamps[nextCombatActionIndex] && inAttackRange)
            {
                int actionIndex = nextCombatActionIndex;

                int actionId = entity.actionIds[nextCombatActionIndex];
                // Entity won't be able to perform a combat action until the global cooldown is over
                nextActionTimestamp = Time.RealtimeSinceStartup + Mathf.Max(entity.inactionTimes[actionIndex], entity.globalCooldowns[actionIndex]);
                // This specific action can't happen until its cooldown is over
                entity.actionCooldownTimestamps[actionIndex] = Time.RealtimeSinceStartup + entity.actionCooldowns[actionIndex];

                MobMonitor.TrackingLog(entity.entityId, $"now attacking {other.entityId} with action id {actionId}");

                var targetEntityId = entity.selfTargetActions[nextCombatActionIndex] ? entity.entityId : other.entityId;

                SpacetimeRegionService.Conn.Db.AttackTimer.OnBeforeDelete += AttackTimer_OnBeforeDelete;

                waitOnAttackCallback = true;
                attackCallbackDeadline = Time.RealtimeSinceStartup + entity.actionLeadInTimes[actionIndex] + ATTACK_CALLBACK_GRACE_SECONDS;

                SpacetimeRegionService.Conn.Reducers.AttackStart(new Spacetime.EntityAttackRequest
                {
                    DefenderEntityId = targetEntityId,
                    AttackerEntityId = entity.entityId,
                    CombatActionId = actionId,
                    AttackerType = entity.entityType,
                    DefenderType = entity.selfTargetActions[nextCombatActionIndex] ? entity.entityType : other.entityType,
                });
                Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "AttackStart"]).Inc();

                entity.StopMove();

                PickNextCombatAction(); // Prepare pre-emptively the next action

                // Act after finishing animation
                return (null, Time.RealtimeSinceStartup + Mathf.Max(entity.inactionTimes[actionIndex], entity.actionLeadInTimes[actionIndex]));
            }

            // Engaged in pursuit or figting a specific target, ignores herd boundaries
            if (act)
            {
                // But first, if we're too far from our last idle spot we will backtrack
                if (entity.position.DistanceTo(entity.lastIdlePosition) > entity.deaggroRange)
                {
                    MobMonitor.TrackingLog(entity.entityId, $"went too far chasing {other.entityId} and will return to ({entity.lastIdlePosition.Coordinates.X},{entity.lastIdlePosition.Coordinates.Z})");
                    UpdateTarget(null);
                    ClearThreats();
                    return (Transition.Evasion, 0f);
                }

                if (distance > 1f)
                {
                    MobMonitor.TrackingLog(entity.entityId, $"chasing {other.entityId}");

                    // When under attack cooldown, stay 1 tile away. When able to attack, try to overlap (attacking will stop the mob)
                    // (also move adjacent to an immobile target)
                    var distanceFromTarget = (int)(other.radius + entity.radius);
                    if (Time.RealtimeSinceStartup >= nextActionTimestamp && other.destination != other.position)
                    {
                        distanceFromTarget = Mathf.Max(0, distanceFromTarget - 1);
                    }

                    FloatHexTile destination;

                    // If moving towards each other, stop at attack range from the other's destination to avoid bypassing the target
                    var otherDir = (other.destination.ToCenterPositionVector2() - other.position.ToCenterPositionVector2()).normalized;
                    var myDir = (entity.destination.ToCenterPositionVector2() - entity.position.ToCenterPositionVector2()).normalized;
                    if (Vector2.Dot(otherDir, myDir) < -0.66f)
                    {
                        destination = other.destination;
                        distanceFromTarget += Mathf.CeilToInt(entity.attackRanges[nextCombatActionIndex]);
                    }
                    else
                    {
                        destination = other.localTile;
                    }

                    if (entity.StartMove(destination, entity.maxSpeed, distanceFromTarget, entity.AvoidsLight()))
                    {
                        if (previousTarget != other)
                        {
                            UpdateTarget(other);
                        }

                        // Move towards the target
                        return (null, Time.RealtimeSinceStartup + 0.5f);
                    }

                    // Will be added in unreachable on next scan
                }
                return (null, null);
            }
            return (null, null);
        }


        private void AttackTimer_OnBeforeDelete(EventContext context, AttackTimer row)
        {
            if (row.AttackerEntityId == entity.entityId)
            {
                StopWaitingOnAttackCallback();
            }
        }
    }
}

