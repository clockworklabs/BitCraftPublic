using BitCraft.Spacetime;
using System.Collections.Generic;
using System;
using SpacetimeDB;

namespace BitCraft.MobMonitor
{

    public class MobMovement
    {
        private ulong EntityId;
        public bool IsMoving { get; private set; }

        private List<WorldPathFinder.PathfindingResult.PathNode> PathToFollow = [];
        private int CurPathToFollowIndex;
        public bool IsSliding { get; private set; }

        private FloatHexTile PathStartTile;
        private FloatHexTile PathNextTile;

        public Vector2 LocalPosition { get; private set; }
        private float MoveSegmentDuration { get; set; }
        private float MoveSegmentStartTimestamp { get; set; }

        private uint Dimension;
        private float Speed;
        private float TargetDistanceSq;

        private Vector2 StartPosition { get; set; }
        public Vector2 EndPosition { get; private set; }

        public Vector2 PathEndPosition { get; private set; }

        public float CurrentSpeed => Speed;

        public void Init(ulong entityId, FloatHexTile coord)
        {
            if (EntityId != 0 && MobMonitor.Instance.Mobs[entityId].currentHealth <= 0f)
            {
                return;
            }

            EntityId = entityId;
            IsMoving = false;
            LocalPosition = coord.ToCenterPositionVector2();
            Dimension = coord.Dimension;
        }

        public void StartLocalMove(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, float speed, bool slideOff)
        {
            IsMoving = true;
            Speed = speed;
            if (ActiveBuffState.TryGet(EntityId, out var activeBuffs))
            {
                var movementMultiplierStat = 1f;
                foreach (var buff in activeBuffs.ActiveBuffs)
                {
                    if (activeBuffs.BuffRemainingTime(buff.BuffId) > 0)
                    {
                        var buffDesc = SpacetimeRegionService.Conn.Db.BuffDesc.Id.Find(buff.BuffId);
                        foreach (var stat in buffDesc.Stats)
                        {
                            if (stat.Id == CharacterStatType.MovementMultiplier)
                            {
                                // Movement multiplier should always be set as a percentage
                                if (stat.IsPct)
                                {
                                    movementMultiplierStat += stat.Value;
                                }
                            }
                        }
                    }
                }
                Speed *= movementMultiplierStat;
            }

            PathToFollow = pathToFollow ?? [];
            CurPathToFollowIndex = -1;
            IsSliding = slideOff;
            if (pathToFollow.Count >= 2)
            {
                MoveNextNode();
            }
            else
            {
                StopMove();
            }
        }

        public void StopMove(bool force = false)
        {
            //Stops you where you are instead of canceling move and reverting your position
            if (!IsMoving && !force)
            {
                return;
            }
            IsSliding = false;
            IsMoving = false;

            var curTile = FloatHexTile.FromPosition(LocalPosition, Dimension);
            PathStartTile = PathNextTile = curTile;
            PathToFollow = [];

            MoveEnemy(EntityId, curTile, curTile, 0);
        }

        private void MoveNextNode() 
        {
            CurPathToFollowIndex++;
            if (CurPathToFollowIndex < PathToFollow.Count - 1)
            {
                PathStartTile = PathToFollow[CurPathToFollowIndex].Position;
                PathNextTile = PathToFollow[CurPathToFollowIndex + 1].Position;
                var moveType = PathToFollow[CurPathToFollowIndex + 1].MoveType;

                MoveSegmentDuration = TravelTime(PathStartTile, PathNextTile, moveType, Speed);
                MoveSegmentStartTimestamp = Time.RealtimeSinceStartup;

                StartPosition = PathStartTile.ToCenterPositionVector2();
                EndPosition = PathNextTile.ToCenterPositionVector2();
                PathEndPosition = PathToFollow[^1].Position.ToCenterPositionVector2();

                TargetDistanceSq = (float)(StartPosition - PathNextTile.ToCenterPositionVector2()).magnitude - 0.2f;
                TargetDistanceSq *= TargetDistanceSq;

                MoveEnemy(EntityId, PathStartTile, PathNextTile, MoveSegmentDuration);
            }
            else
            {
                IsSliding = false;
                StopMove();
            }
        }

        private float TravelTime(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, float speed)
        {
            return (float)WorldPathFinder.TravelTime(startTile, endTile, moveType, speed, 1f);
        }

        public void UpdateMovement()
        {
            var t = Time.RealtimeSinceStartup - MoveSegmentStartTimestamp;
            float pct = MoveSegmentDuration > 0f ? Math.Min(1f, t / MoveSegmentDuration) : 1f;
            LocalPosition = Vector2.Lerp(StartPosition, EndPosition, pct);

            if (pct == 1f)
            {
                MoveNextNode();
            }
        }

        private void MoveEnemy(ulong entityId, FloatHexTile startTile, FloatHexTile endTile, float duration)
        {
            var dimensionId = endTile.Dimension;
            DateTime currentTime = DateTime.UtcNow;
            //long unixTime = ((DateTimeOffset)currentTime).ToUnixTimeSeconds();
            //Debug.Log($"[{unixTime}] MoveToTile {endTile.Coordinates.X}, {endTile.Coordinates.Z}");
            var ocStart = startTile.Coordinates.ToOffsetCoordinates();
            var ocEnd = endTile.Coordinates.ToOffsetCoordinates();
            ocStart.X = Math.Clamp(ocStart.X, 1, int.MaxValue);
            ocStart.Z = Math.Clamp(ocStart.Z, 1, int.MaxValue);
            ocEnd.X = Math.Clamp(ocEnd.X, 1, int.MaxValue);
            ocEnd.Z = Math.Clamp(ocEnd.Z, 1, int.MaxValue);

            var request = new EnemyMoveRequest
            {
                EntityId = entityId,
                ChunkIndex = startTile.ChunkCoordinates.ChunkIndex,
                Destination = new OffsetCoordinatesFloat
                {
                    X = ocEnd.X,
                    Z = ocEnd.Z,
                    Dimension = dimensionId
                },
                Origin = new OffsetCoordinatesFloat
                {
                    X = ocStart.X,
                    Z = ocStart.Z,
                    Dimension = dimensionId
                },
                Duration = duration,
                OverlapPrevention = IsSliding,
            };

            SpacetimeRegionService.EnemyMove(request);
            Metrics.ReducerCalls.WithLabels([Metrics.InstanceName, "EnemyMove"]).Inc();
        }
    }
}

