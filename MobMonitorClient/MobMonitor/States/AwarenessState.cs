using BitCraft.Spacetime;

namespace BitCraft.MobMonitor
{
    // Awareness is a state where the entity has knowledge of an invader on its territory.
    // It will either nudge slowly towards it if it's a prey or away from it if it's threatening.
    internal class AwarenessState : AIState
    {
        public AwarenessState(StateMachine sm) : base(sm) { }

        private MobEntity previousTarget = null;

        public override (Transition?, float?) Tick(bool act)
        {
            if (IsMovingOutOfLights)
            {
                return (Transition.AvoidLights, 0f);
            }

            if (Threatened)
            {
                return (Transition.Combat, 0f);
            }

            var other = entity.TargetOfInterest();
            if (other == null)
            {
                // Ok, crisis averted.
                UpdateTarget(null);
                return (Transition.Idle, null);
            }

            if (previousTarget != other)
            {
                UpdateTarget(other);
            }

            // Stay away from a dangerous enemy, even out of turn. Or attack preys that are close enough.
            // Note: we use aggro range for threat detection for passive enemies. This should probably renamed to "ReactionRange"
            if (other.position.DistanceTo(entity.position) <= entity.aggroRange)
            {
                if (entity.GetAttackingWeight(other, 1f) > 0f)
                {
                    return (Transition.Combat, 0f);
                }
                else if (entity.GetEvasionWeight(other, 1f) > 0)
                {
                    if (entity.MoveAwayFromTarget(other))
                    {
                        // Moving away from target happens out of acting, so we will leave a decent amount of time after the last move segment bringing the mob to safety
                        return (null, Time.RealtimeSinceStartup + RandomUtil.Range(entity.minAwarenessTickSec, entity.maxAwarenessTickSec));
                    }
                }
            }

            // Detected something that's either a prey or a menace. Will wander less often around and will elect generally distance towards or away the target depending on its aggressivity.
            if (act)
            {
                MobMonitor.TrackingLog(entity.entityId, $"is aware of {other.entityId}");

                if (entity.PickRandomDestination(10f, 20f, out var destinationTile))
                {
                    var movementDp = entity.GetMovementDotProduct(destinationTile, other.position);
                    var attackingScore = entity.GetAttackingWeight(other, 1f);
                    var evadingScore = entity.GetEvasionWeight(other, 1f);
                    // While aware, cancel a destination that would go away from a prey or a destionation that would go closer to a predator
                    // On equal values, accept any destination as normal
                    if (attackingScore > evadingScore && movementDp < entity.awarenessDestinationThreshold)
                    {
                        // Don't do anything this frame, direction is wrong.
                        return (null, null);
                    }
                    else if (attackingScore < evadingScore && movementDp > -entity.awarenessDestinationThreshold)
                    {
                        // Don't do anything this frame, direction is wrong.
                        return (null, null);
                    }

                    if (entity.StartMove(destinationTile, entity.minSpeed, 0, true))
                    {
                        // TODO: Add some parameters/data
                        return (null, Time.RealtimeSinceStartup + RandomUtil.Range(entity.minAwarenessTickSec, entity.maxAwarenessTickSec));
                    }
                }
            }

            return (null, null);
        }

        private void UpdateTarget(MobEntity target)
        {
            if (target != previousTarget)
            {
                previousTarget = target;
                entity.targetEntityId = target?.entityId ?? 0;
                SpacetimeRegionService.Conn.Reducers.TargetUpdate(new TargetUpdateRequest() { OwnerEntityId = entity.entityId, TargetEntityId = target?.entityId ?? 0 });
                Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "TargetUpdate"]).Inc();
            }
        }

    }
}

