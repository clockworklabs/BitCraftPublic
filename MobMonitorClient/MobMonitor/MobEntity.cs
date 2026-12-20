//#define DEBUG_AI_STATE

using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.MobMonitor
{
    delegate void StateUpdate();

    public enum State
    {
        Idle = 0,
        Aware,          // Detected something that's either a prey or a menace. Will wander less often around and will elect generally distance towards or away the target depending on its aggressivity.
        Fighting,       // Engaged in pursuit or figting a specific target, ignores herd boundaries
        Retreating,     // Actively running away from a specific enemy, ignores herd boundaries
        Returning,      // Returns towards its herd. This will happen after fighting or when idle outside herd radius.
        MoveAwayFromLights,
    };

    public class MobEntity
    {
        const float DISTANCE_WEIGHT = 1f;
        const float ATTACKDEFENSE_LEVEL_WEIGHT = 100f;

        public ulong entityId;
        public FloatHexTile position;
        public FloatHexTile destination;
        public ulong targetEntityId;
        public int targetingMatrixId;
        public State state;
        public float currentHealth;
        public float maxHealth;
        public EntityType entityType;
        public int attackLevel;
        public int defenseLevel;
        public bool inCombat;
        public FloatHexTile lastIdlePosition;
        public int pathfindingId;
        public float radius;
        public float evadingTimestamp;

        public virtual Vector2 localPosition => position.ToCenterPositionVector2();
        public FloatHexTile localTile => FloatHexTile.FromPosition(localPosition, position.Dimension);

        public float distanceTo(MobEntity other) => localTile.DistanceTo(other.localTile);

        public virtual void Destroy() { }

        public virtual bool AvoidsLight()
        {
            return attackLevel > 0;
        }

        public void SetEvadingTimestamp(float timestamp)
        {
            evadingTimestamp = timestamp;
        }

        public float GetAttackingWeight(MobEntity other, float inverseDistance)
        {
            if (Time.RealtimeSinceStartup < evadingTimestamp)
            {
                return 0f;
            }

            if (MobMonitor.Instance.Targeting[targetingMatrixId].TryGetValue(other.targetingMatrixId, out var weight))
            {
                float attackRatio = attackLevel - other.defenseLevel;
                if (attackRatio <= 0f)
                {
                    return 0f;
                }
                attackRatio = ATTACKDEFENSE_LEVEL_WEIGHT > 0f ? attackRatio * ATTACKDEFENSE_LEVEL_WEIGHT : 1f;
                var distanceRatio = DISTANCE_WEIGHT > 0f ? DISTANCE_WEIGHT * inverseDistance : 1f;
                return weight * attackRatio * distanceRatio;
            }
            return 0f;
        }

        public virtual float GetEvasionWeight(MobEntity other, float inverseDistance)
        {
            return other.GetAttackingWeight(this, inverseDistance);
        }
    }

    public class EnemyEntity : MobEntity
    {
        const float ATTACK_RANGE_SERVER_MARGIN = 1f;

        public ulong herdEntityId;
        public float nextTimestamp;
        public float nextActionTimestamp;
        public Vector2 detectRangeDayNight; // (day, night)
        public Vector2 aggroRangeDayNight; // (day, night)
        public Vector2 deaggroRangeDayNight; // (day, night)
        public float evadeRange;
        public float deaggroHealthThreshold;
        public bool[] selfTargetActions;
        public int[] actionIds;
        public float[] globalCooldowns;
        public float[] actionCooldowns;
        public float[] actionLeadInTimes;
        public float[] inactionTimes;
        public float[] actionCooldownTimestamps;
        public float[] attackRanges;
        private MobMovement movement;
        public float nextRedirectTimestamp;
        public float minSpeed;
        public float maxSpeed;
        public float awarenessDestinationThreshold;
        public float minAwarenessTickSec;
        public float maxAwarenessTickSec;
        public FloatHexTile herdLocation;
        public float combatImmunityEndTimestamp;

        public Dictionary<ulong, AwarenessEntry> awareness = new Dictionary<ulong, AwarenessEntry>();

        public int roamingDistance => (int)MobMonitor.Instance.Herds[herdEntityId].roamingDistance;

        public double detectRange => DayNightCycle.IsDay ? detectRangeDayNight.x : detectRangeDayNight.y;
        public double aggroRange => DayNightCycle.IsDay ? aggroRangeDayNight.x : aggroRangeDayNight.y;
        public double deaggroRange => DayNightCycle.IsDay ? deaggroRangeDayNight.x : deaggroRangeDayNight.y;

        public bool IsSliding => movement.IsSliding;
        public bool IsMoving => movement.IsMoving;

        public float CurrentSpeed => movement.CurrentSpeed;

        public override Vector2 localPosition => movement.LocalPosition;

        public void UpdateFromStaticData(EnemyDesc enemyDesc)
        {
            maxHealth = enemyDesc.MaxHealth;
            defenseLevel = enemyDesc.DefenseLevel;
            attackLevel = enemyDesc.AttackLevel;
            aggroRangeDayNight = new Vector2(enemyDesc.DaytimeAggroRange, enemyDesc.NighttimeAggroRange);
            deaggroRangeDayNight = new Vector2(enemyDesc.DaytimeDeaggroRange, enemyDesc.NighttimeDeaggroRange);
            evadeRange = enemyDesc.EvadeRange;
            detectRangeDayNight = new Vector2(enemyDesc.DaytimeDetectRange, enemyDesc.NighttimeDetectRange);
            deaggroHealthThreshold = enemyDesc.DeaggroHealthThreshold;
            targetingMatrixId = enemyDesc.TargetingMatrixId;
            actionIds = enemyDesc.CombatActionsIds.ToArray();
            globalCooldowns = actionIds.Select(a => SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a).GlobalCooldown).ToArray();
            actionCooldowns = actionIds.Select(a => SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a).Cooldown).ToArray();
            actionLeadInTimes = actionIds.Select(a => SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a).LeadInTime).ToArray();
            inactionTimes = actionIds.Select(a => SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a).InactionTime).ToArray();

            actionCooldownTimestamps = new float[actionCooldowns.Length];
            selfTargetActions = actionIds.Select(a => SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a).IsSelfTargeting).ToArray();

            // The server validates against MaxRange using its own interpolated positions, which can differ from ours.
            // Keep a margin below MaxRange so we don't fire attacks the server rejects (e.g. range 30 / max range 30 throws).
            attackRanges = actionIds.Select(a =>
            {
                var action = SpacetimeRegionService.Conn.Db.CombatActionDesc.Id.Find(a);
                if (action.IsSelfTargeting)
                {
                    return (float)action.Range;
                }
                return Mathf.Max(0f, Mathf.Min(action.Range, action.MaxRange - ATTACK_RANGE_SERVER_MARGIN));
            }).ToArray();
            pathfindingId = enemyDesc.PathfindingId;
            minSpeed = enemyDesc.MinSpeed;
            maxSpeed = enemyDesc.MaxSpeed;
            awarenessDestinationThreshold = enemyDesc.AwarenessDestinationThreshold;
            minAwarenessTickSec = enemyDesc.MinAwarenessTickSec;
            maxAwarenessTickSec = enemyDesc.MaxAwarenessTickSec;
            radius = enemyDesc.Radius;
        }

        public virtual void InitMovement()
        {
            movement = new MobMovement();
            movement.Init(entityId, position);
        }

        public void ResetMovement()
        {
            movement.Init(entityId, position);
        }

        public void StopMove(bool force = false)
        {
            if (force || (IsMoving && !IsSliding))
            {
                movement.StopMove(force);
            }
        }

        public WorldPathFinder.PathfindingResult PathTo(FloatHexTile destination, int distanceFromTarget, bool checkLightCache)
        {
            if (distanceFromTarget > 0)
            {
                return WorldPathFinder.ShortestEnemyPathToNeighbor(localTile, (SmallHexTile)destination, pathfindingId, checkLightCache, distanceFromTarget);
            }

            return WorldPathFinder.ShortestEnemyPath(localTile, destination, pathfindingId, checkLightCache);
        }

        public bool StartMove(FloatHexTile destination, float speed, int distanceFromTarget, bool checkLightCache, bool slideOff = false)
        {
            if (speed <= 0f)
            {
                return false;
            }

            WorldPathFinder.PathfindingResult path = PathTo(destination, distanceFromTarget, checkLightCache);
            if (!path.FoundPathToTarget)
            {
                return false;
            }

            movement.StartLocalMove(path.Path, speed, slideOff);
            return true;
        }

        public bool InHerdRadius(FloatHexTile targetPosition)
        {
            return herdLocation.DistanceTo(targetPosition) <= roamingDistance;
        }

        public bool PickRandomDestination(float minRange, float maxRange, out FloatHexTile destinationTile)
        {
            // Attempt picking a random position around
            // (note: we could add points of interests like resources or other linked agents and add tags to filter them to static data)
            // ... but for now emulate roughly what we have in the eaial          
            var wasInHerdRadius = InHerdRadius(position);

            float distance = RandomUtil.Range(minRange, maxRange);
            Vector2 offset = new(RandomUtil.Range(-1f, 1f), RandomUtil.Range(-1f, 1f));
            while (offset == Vector2.zero)
            {
                offset = new Vector2(RandomUtil.Range(-1f, 1f), RandomUtil.Range(-1f, 1f));
            }
            offset = offset.normalized * distance;
            Vector2 destination = localPosition + offset;
            destinationTile = FloatHexTile.FromPosition(destination, position.Dimension);

            var isInHerdRadius = InHerdRadius(destinationTile);

            // Out of bounds is never valid
            if (!Dimensions.IsInBounds(Dimensions.CurrentDimension, destinationTile.ParentLargeTile))
            {
                return false;
            }
            // In herd radius is always valid
            if (isInHerdRadius)
            {
                return true;
            }
            // Leaving herd is never valid
            if (wasInHerdRadius)
            {
                return false;
            }
            // Outside herd => outside herd is only valid if it brings the mob closer to the herd center
            return herdLocation.DistanceTo(destinationTile) <= herdLocation.DistanceTo(position);
        }

        public double GetMovementDotProduct(FloatHexTile destinationTile, FloatHexTile mobHexTile)
        {
            var otherPosition = mobHexTile.ToCenterPositionVector2();
            var previousPosition = localPosition;
            var nextPosition = destinationTile.ToCenterPositionVector2();

            var v1 = otherPosition - previousPosition;
            var v2 = nextPosition - previousPosition;
            return Vector2.Dot(v1, v2);
        }

        public void StampIdlePosition()
        {
            lastIdlePosition = position;
        }

        public bool MoveAwayFromTarget(MobEntity other)
        {
            Vector2 targetVector = (localPosition - other.position.ToCenterPositionVector2()).normalized;
            bool redirect = !movement.IsMoving;
            if (IsMoving)
            {
                if (Time.RealtimeSinceStartup < nextRedirectTimestamp)
                {
                    return false;
                }

                var previousVector = (movement.PathEndPosition - localPosition).normalized;
                // Off-course, redirect the fleeing mob
                var dp = Vector2.Dot(previousVector, targetVector);
#if DEBUG_AI_STATE
                var debug = new CheatSetDebugAiState
                {
                    CurrentDestination = FloatHexTile.FromPosition(movement.PathEndPosition, position.Dimension).ToFloatOffsetCoordinates(),
                    TargetEntityId = other.entityId,
                    TargetPosition = other.position.ToFloatOffsetCoordinates(),
                    CurrentPosition = FloatHexTile.FromPosition(localPosition, position.Dimension).ToFloatOffsetCoordinates(),
                    EntityId = entityId,
                    Dp = dp,
                };
                Reducer.CheatSetAiDebugState(debug);
#endif
                redirect |= dp < 0.667f;
                // Almost to destination, redirect the fleeing mob
                redirect |= (movement.PathEndPosition - localPosition).sqrMagnitude < 5f * 5f;
            }
            if (redirect)
            {
                float d = distanceTo(other);
                // between 50% to 100% speed
                float ratio = 1f - 0.5f * Mathf.Clamp01((float)(d / aggroRange));
                float speed = minSpeed + (maxSpeed - minSpeed) * ratio;

                Log.Verbose($"Mob {entityId} is running away from {other.entityId} - ratio {ratio} speed {speed}");
                nextRedirectTimestamp = Time.RealtimeSinceStartup + 1f;
                var destinationTile = FloatHexTile.FromPosition(localPosition + targetVector * HexMetrics.InnerRadius * RandomUtil.Range(10f, 20f), position.Dimension);
                StartMove(destinationTile, speed, 0, false);
                return true;
            }
            return false;
        }

        public void Move()
        {
            if (IsMoving)
            {
                movement.UpdateMovement();
            }
        }

        public MobEntity TargetOfInterest()
        {
            // Find highest threat target or highest score target
            ulong target = 0;
            float maxThreat = 0f;
            float maxInterestScore = 0f;
            foreach (var (entityId, entry) in awareness)
            {
                // Ignore out-of-reach preys; however be wary of out-of-reach predators.
                if (entry.canBeAttacked && !entry.reachable)
                {
                    continue;
                }
                if (entry.threat > maxThreat && entry.interestScore > 0)    // threat but interest of 0 means immune to attack (light or buff)
                {
                    maxThreat = entry.threat;
                    target = entityId;
                }
                else if (maxThreat == 0f && entry.interestScore > maxInterestScore)
                {
                    maxInterestScore = entry.interestScore;
                    target = entityId;
                }
            }
            return target == 0 ? null : MobMonitor.Instance.Mobs[target];
        }
    }

    public class PlayerEntity : MobEntity
    {
        private float moveStartTime;
        private float moveEndTime;

        public PlayerEntity()
        {
            moveStartTime = 0f;
            moveEndTime = 1f;
        }

        public void OnPlayerMoved(PlayerMoveRequest request)
        {
            moveStartTime = Time.RealtimeSinceStartup;
            moveEndTime = moveStartTime + request.Duration;
        }

        public override Vector2 localPosition
        {
            get
            {
                var mes = MobileEntityState.Get(entityId);
                var ratio = (Time.RealtimeSinceStartup - moveStartTime) / (moveEndTime - moveStartTime);
                return Vector2.Lerp(mes.Location.ToCenterPositionVector2(), mes.Destination.ToCenterPositionVector2(), ratio);
            }
        }
    }

    public class BuildingEntity : MobEntity
    {
        public void UpdateFromStaticData(BuildingDesc buildingDesc)
        {
            maxHealth = buildingDesc.MaxHealth;
            defenseLevel = buildingDesc.DefenseLevel;
        }
    }

}
