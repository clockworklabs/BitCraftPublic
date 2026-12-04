using BitCraft;
using BitCraft.Spacetime;

namespace BotClient.Bots.Components
{
    public class BotMovement(DbConnection regionConnection)
    {
        private ulong EntityId;
        public bool IsMoving { get; private set; }

        private List<WorldPathFinder.PathfindingResult.PathNode> PathToFollow = new List<WorldPathFinder.PathfindingResult.PathNode>(0);
        private int CurPathToFollowIndex;

        private FloatHexTile PathStartTile;
        private FloatHexTile PathNextTile;

        public Vector2 LocalPosition { get; private set; }
        public FloatHexTile LocalFloatCoordinates => FloatHexTile.FromPosition(LocalPosition, Dimension);
        private float MoveSegmentDuration { get; set; }
        private float MoveSegmentStartTimestamp { get; set; }
        public uint Dimension { get; private set; }

        private float Speed;
        private float TargetDistanceSq;
        private bool IsRunning;
        private Action CompletedCallback;

        private Vector2 StartPosition { get; set; }
        public Vector2 EndPosition { get; private set; }

        public Vector2 PathEndPosition { get; private set; }

        public void Init(ulong entityId, FloatHexTile coord)
        {
            EntityId = entityId;
            IsMoving = false;
            LocalPosition = coord.ToCenterPositionVector2();
            Dimension = coord.Dimension;
        }

        public void StartLocalMove(List<WorldPathFinder.PathfindingResult.PathNode> pathToFollow, bool isRunning, float speed, Action onCompleted)
        {
            IsMoving = true;
            Speed = speed;
            PathToFollow = pathToFollow ?? new List<WorldPathFinder.PathfindingResult.PathNode>(0);
            CurPathToFollowIndex = -1;
            IsRunning = isRunning;
            CompletedCallback = onCompleted;
            
            if (pathToFollow.Count >= 2)
            {
                MoveNextNode();
            }
            else
            {
                StopMove();
                onCompleted?.Invoke();
            }
        }

        public void StopMove()
        {
            //Stops you where you are instead of canceling move and reverting your position
            if (!IsMoving)
            {
                return;
            }
            IsMoving = false;

            var curTile = FloatHexTile.FromPosition(LocalPosition, Dimension);
            PathStartTile = PathNextTile = curTile;
            PathToFollow = new List<WorldPathFinder.PathfindingResult.PathNode>(0);

            MoveBot(EntityId, curTile, curTile, 0, WorldPathFinder.MoveType.FinishMove);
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
                MoveSegmentStartTimestamp = Time.realtimeSinceStartup;

                StartPosition = PathStartTile.ToCenterPositionVector2();
                EndPosition = PathNextTile.ToCenterPositionVector2();
                PathEndPosition = PathToFollow[^1].Position.ToCenterPositionVector2();

                TargetDistanceSq = (float)(StartPosition - PathNextTile.ToCenterPositionVector2()).magnitude - 0.2f;
                TargetDistanceSq *= TargetDistanceSq;

                MoveBot(EntityId, PathStartTile, PathNextTile, MoveSegmentDuration, moveType);
            }
            else
            {
                StopMove();
                CompletedCallback?.Invoke();
            }
        }

        private float TravelTime(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, float speed)
        {
            return WorldPathFinder.TravelTime(startTile, endTile, moveType, speed, 1f);
        }

        public void UpdateMovement()
        {
            var t = Time.realtimeSinceStartup - MoveSegmentStartTimestamp;
            float pct = MoveSegmentDuration > 0f ? Math.Min(1f, t / MoveSegmentDuration) : 1f;
            LocalPosition = Vector2.Lerp(StartPosition, EndPosition, pct);

            if (pct == 1f)
            {
                MoveNextNode();
            }
        }


        private void MoveBot(ulong entityId, FloatHexTile startTile, FloatHexTile endTile, float duration, WorldPathFinder.MoveType moveType)
        {
            var ocStart = startTile.Coordinates.ToOffsetCoordinates();
            var ocNext = endTile.Coordinates.ToOffsetCoordinates();

            var origin = new OffsetCoordinatesFloat()
            {
                X = ocStart.X,
                Z = ocStart.Z,
                Dimension = startTile.Coordinates.Dimension,
            };

            var destination = new OffsetCoordinatesFloat()
            {
                X = ocNext.X,
                Z = ocNext.Z,
                Dimension = endTile.Coordinates.Dimension,
            };
            
            regionConnection.Reducers.PlayerMove(new PlayerMoveRequest()
            {
                IsRpWalk = !IsRunning,
                Destination = destination,
                Origin = origin,
                Duration = duration,
                MoveType = (int)moveType
            });
        }
    }
}
