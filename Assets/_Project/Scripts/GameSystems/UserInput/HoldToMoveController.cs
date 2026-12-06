using BitCraft.Spacetime;
using BitCraft;
using BitCraft.UI.Randy;
using UnityEngine;

public class HoldToMoveController
{
    public static PathfindingDesc PathfindingSettings => WorldPathFinder.LocalPlayerSettings();
    private static Transform MovingTransform => DeployableEntity.Local != null ? DeployableEntity.Local.transform : Player.Local.transform;

    private const float MoveRequestInterval = 0.2f;
    private const float PlayerRadius = 1.3f;
    private const float NearObstacleDistance = PlayerRadius * 2f;
    private const float LargeHexTileRaycastDistance = 3.5f;
    private const float MinMoveDistance = 0.05f;
    private static readonly Quaternion LeftRotation = Quaternion.AngleAxis(-90, Vector3.up);
    private static readonly Quaternion RightRotation = Quaternion.AngleAxis(90, Vector3.up);

    private float _lastSendTime;
    private bool ShouldThrottleMoveRequest => Time.time < _lastSendTime + MoveRequestInterval;
    private static FloatHexTile LastSentOrigin;

    #region Private Methods

    private static Vector3 GetMoveDirection(CameraController cameraController, Vector3 mousePosition, out FloatHexTile? mouseTile)
    {
        var ray = cameraController.Camera.ScreenPointToRay(mousePosition);
        mouseTile = null;
        var plane = new Plane(Vector3.down, MovingTransform.position.y);

        if (!plane.Raycast(ray, out var distance))
        {
            return new Vector3(ray.direction.x, 0f, ray.direction.z).normalized;
        }

        var mouseWorldPosition = ray.GetPoint(distance);
        mouseTile = FloatHexTile.FromPosition(mouseWorldPosition, Player.Local.Dimension);
        var positionDelta = mouseWorldPosition - MovingTransform.position;

        return positionDelta.magnitude > PlayerRadius * 2 ? positionDelta.normalized : Vector3.zero;
    }

    private static Vector3 GetMoveDirection(CameraController cameraController, Vector2 moveInput) => Quaternion.AngleAxis(cameraController.Camera.transform.rotation.eulerAngles.y, Vector3.up) * new Vector3(moveInput.x, 0f, moveInput.y);

    private void Move(Vector3 moveDirection, bool isEnd, FloatHexTile? mouseTile, bool pathfindOnEnd)
    {
        var playerFloatHexTile = DeployableEntity.Local != null ? DeployableEntity.Local.LocalFloatCoordinates : Player.Local.LocalFloatCoordinates;
        var playerSmallHexTile = playerFloatHexTile.ParentSmallTile;

        float movementSpeed;
        if (DeployableEntity.Local == null)
        {
            // Refresh the player's base speed when going in and out of water.
            Player.Local.UpdateSwim(false);
            Player.Local.UpdateSpeed(false);
            movementSpeed = Player.Local.SpeedOnPossiblyPavedTile(Player.Local.Speed, playerSmallHexTile);
        }
        else
        {
            // Deployable speed already includes pavement. Sample at the segment origin.
            movementSpeed = DeployableEntity.Local.UpdateSpeed(playerFloatHexTile);
        }
        var playerPosition = playerFloatHexTile.ToCenterPosition();
        var playerLargeHexTile = LargeHexTile.FromPosition(playerPosition, playerFloatHexTile.Dimension);
        var leftRaycastOrigin = playerPosition + LeftRotation * moveDirection * PlayerRadius;
        var rightRaycastOrigin = playerPosition + RightRotation * moveDirection * PlayerRadius;

        if (CharacterStatsState.Stat(Player.LocalEntityId, CharacterStatType.MovementMultiplier) <= 0.01f && Player.Local.Deployable == null)
        {
            UIState.ShowBannerNotification("Can't move", NotificationSeverity.ActionDenied);
            PlayerActionController.Shared.DisableHoldToMoveOnce();
            return;
        }

        // Allow the player to move if currently inside a hitbox or wall
        var playerIsInHitbox = IsWallOrHitbox(playerSmallHexTile);
        var moveType = WorldPathFinder.MoveType.Walk;
        if (!playerIsInHitbox)
        {
            if (DetectCliffsAndTransitions(playerSmallHexTile, playerLargeHexTile, moveDirection, leftRaycastOrigin, isEnd, out var cliffOrTransitionDestination, out moveType) ||
                DetectCliffsAndTransitions(playerSmallHexTile, playerLargeHexTile, moveDirection, playerPosition, isEnd, out cliffOrTransitionDestination, out moveType) ||
                DetectCliffsAndTransitions(playerSmallHexTile, playerLargeHexTile, moveDirection, rightRaycastOrigin, isEnd, out cliffOrTransitionDestination, out moveType))
            {
                var destination = FloatHexTile.FromPosition(cliffOrTransitionDestination, playerFloatHexTile.Dimension);
                if (playerFloatHexTile.DistanceTo(destination) < MinMoveDistance)
                {
                    return;
                }

                var travelTime = WorldPathFinder.TravelTime(playerFloatHexTile, destination, moveType, movementSpeed, 1f);

                if (moveType == WorldPathFinder.MoveType.Walk)
                {
                    HandleAnimationAndSendMoveRequests(playerFloatHexTile, destination, destination, travelTime, travelTime, moveType, isEnd, pathfindOnEnd);
                    return;
                }

                SendMoveRequest(playerFloatHexTile, destination, moveType, false, travelTime);
                AnimateLocalPlayer(playerFloatHexTile, destination, moveType, travelTime);
                return;
            }

            if (DetectWallAndHitbox(playerSmallHexTile, playerLargeHexTile, moveDirection, leftRaycastOrigin, isEnd, out var wallOrHitboxDestination) ||
                DetectWallAndHitbox(playerSmallHexTile, playerLargeHexTile, moveDirection, playerPosition, isEnd, out wallOrHitboxDestination) ||
                DetectWallAndHitbox(playerSmallHexTile, playerLargeHexTile, moveDirection, rightRaycastOrigin, isEnd, out wallOrHitboxDestination))
            {
                var destination = FloatHexTile.FromPosition(wallOrHitboxDestination, playerFloatHexTile.Dimension);
                if (playerFloatHexTile.DistanceTo(destination) < MinMoveDistance)
                {
                    return;
                }

                var travelTime = WorldPathFinder.TravelTime(playerFloatHexTile, destination, moveType, movementSpeed, 1f);

                HandleAnimationAndSendMoveRequests(playerFloatHexTile, destination, destination, travelTime, travelTime, WorldPathFinder.MoveType.Walk, isEnd, pathfindOnEnd);
                return;
            }

        }

        float localMoveDistance = 1f;
        if (DeployableEntity.Local != null && !isEnd)
        {
            // A fast deployable can finish a one-unit segment in less than a frame.
            // Give interpolation two frames of travel within the collision probes' reach.
            localMoveDistance = Mathf.Clamp(movementSpeed * Time.deltaTime * 2f, 1f, NearObstacleDistance);
        }
        var localDestination = FloatHexTile.FromPosition(playerPosition + moveDirection * localMoveDistance, playerFloatHexTile.Dimension);

        if (isEnd && mouseTile.HasValue)
        {
            // keep the tile pointed by the mouse as the end destination of the hold-to-move
            localDestination = mouseTile.Value;
        }

        var remoteDestination = FloatHexTile.FromPosition(playerPosition + moveDirection / MoveRequestInterval * 1.5f, playerFloatHexTile.Dimension);
        var localTravelTime = WorldPathFinder.TravelTime(playerFloatHexTile, localDestination, moveType, movementSpeed, 1f);
        var remoteTravelTime = WorldPathFinder.TravelTime(playerFloatHexTile, remoteDestination, moveType, movementSpeed, 1f);

        HandleAnimationAndSendMoveRequests(playerFloatHexTile, localDestination, remoteDestination, localTravelTime, remoteTravelTime, WorldPathFinder.MoveType.Walk, isEnd, pathfindOnEnd);
    }

    private static bool DetectCliffsAndTransitions(SmallHexTile playerSmallHexTile, LargeHexTile playerLargeHexTile, Vector3 moveDirection, Vector3 raycastOrigin, bool isEnd, out Vector3 destination, out WorldPathFinder.MoveType moveType)
    {
        var raycastDestination = raycastOrigin + moveDirection * LargeHexTileRaycastDistance;

        foreach (var (intersectingLargeHexTile, intersectionPoint) in HexTerrainUtil.GetIntersectingLargeHexTiles((raycastOrigin, raycastDestination)))
        {
            var distanceSqr = (intersectionPoint - raycastOrigin).sqrMagnitude;

            if (WorldPathFinder.IsImpassableCliff(playerLargeHexTile, intersectingLargeHexTile, PathfindingSettings) ||
                !WorldPathFinder.CanWalkInWater(intersectingLargeHexTile, PathfindingSettings))
            {
                if (distanceSqr <= NearObstacleDistance * NearObstacleDistance)
                {
                    destination = GetGlancingDestination(playerSmallHexTile, playerLargeHexTile, intersectingLargeHexTile, moveDirection);
                    moveType = WorldPathFinder.MoveType.Walk;
                    return true;
                }

                break;
            }

            if (!WorldPathFinder.DoTilesRequireTransition(playerLargeHexTile, intersectingLargeHexTile, PathfindingSettings, out var startOffset, out var endOffset, out var transitionMoveType) ||
                distanceSqr > Mathf.Pow(startOffset, 2))
            {
                continue;
            }

            if (IsTransitionBlocked(playerSmallHexTile, playerLargeHexTile, intersectingLargeHexTile, intersectionPoint + moveDirection * endOffset, transitionMoveType))
            {
                destination = GetGlancingDestination(playerSmallHexTile, playerLargeHexTile, intersectingLargeHexTile, moveDirection);
                moveType = WorldPathFinder.MoveType.Walk;
                return true;
            }

            destination = intersectionPoint + moveDirection * endOffset;
            moveType = transitionMoveType;
            return true;
        }

        destination = Vector3.zero;
        moveType = WorldPathFinder.MoveType.None;
        return false;
    }

    // Check if transition destination is blocked by a hitbox footprint or if it's on invalid terrain.
    private static bool IsTransitionBlocked(SmallHexTile playerSmallHexTile, LargeHexTile playerLargeHexTile, LargeHexTile intersectingLargeHexTile, Vector3 destination, WorldPathFinder.MoveType moveType)
    {
        // Check that we are not landing on/close to a tile with a hitbox
        foreach (var tile in HexGridUtil.CircleCast.CalculateCircleCollisions(destination, playerSmallHexTile.Dimension, PlayerRadius))
        {
            // Check that we are not landing too close to a hitbox at the end of a transition
            if (tile != playerSmallHexTile && IsWallOrHitbox(tile))
            {
                return true;
            }
        }

        // Check that we are not landing on/close a cliff
        var elevationOfFirstLargeTile = TerrainChunks.GetElevation(intersectingLargeHexTile);
        foreach (var tile in HexGridUtil.CircleCast.CalculateCircleCollisionsLarge(destination, playerSmallHexTile.Dimension, PlayerRadius))
        {
            if (tile != intersectingLargeHexTile && tile != playerLargeHexTile)
            {
                if (TerrainChunks.GetElevation(tile) != elevationOfFirstLargeTile)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool DetectWallAndHitbox(SmallHexTile playerSmallHexTile, LargeHexTile playerLargeHexTile, Vector3 moveDirection, Vector3 raycastOrigin, bool isEnd, out Vector3 glancingDestination)
    {
        var raycastDestination = raycastOrigin + moveDirection * NearObstacleDistance;

        foreach (var (intersectingSmallHexTile, _) in HexTerrainUtil.GetIntersectingSmallHexTiles((raycastOrigin, raycastDestination)))
        {
            if (!IsWallOrHitbox(intersectingSmallHexTile))
            {
                continue;
            }

            glancingDestination = GetGlancingDestination(playerSmallHexTile, playerLargeHexTile, intersectingSmallHexTile, moveDirection);
            return true;
        }

        glancingDestination = Vector3.zero;
        return false;
    }

    private static bool IsWallOrHitbox(SmallHexTile smallHexTile)
    {
        return !WorldPathFinder.IsInteriorTileWalkable(smallHexTile) || FootprintTileState.IsHitbox(smallHexTile);
    }

    private static Vector3 GetGlancingDestination(SmallHexTile playerSmallHexTile, LargeHexTile playerLargeHexTile, LargeHexTile destination, Vector3 moveDirection)
    {
        if (!playerLargeHexTile.TryGetDirectionOfImmediateNeighbor(destination, out var directionOfDestination))
        {
            return playerLargeHexTile.ToCenterPosition();
        }

        var neighborSmallHexTile = playerLargeHexTile.CenterTile.Neighbor(directionOfDestination);

        if (IsWallOrHitbox(neighborSmallHexTile) && playerSmallHexTile.TryGetDirectionOfImmediateNeighbor(neighborSmallHexTile, out var directionOfHitbox))
        {
            return neighborSmallHexTile.ToCenterPosition() + GetHitboxNextToCliffOffset(directionOfDestination, directionOfHitbox);
        }

        var isGlancingLeft = Vector3.SignedAngle(directionOfDestination.Forward(), moveDirection, Vector3.up) < 0;
        var adjacentTileDirection = isGlancingLeft ? directionOfDestination.PreviousFlat() : directionOfDestination.NextFlat();
        var adjacentTile = playerLargeHexTile.Neighbor(adjacentTileDirection);
        var isCornerFree = !WorldPathFinder.IsImpassableCliff(playerLargeHexTile, adjacentTile, PathfindingSettings) &&
                           WorldPathFinder.CanWalkInWater(adjacentTile, PathfindingSettings);

        return playerLargeHexTile.ToCenterPosition() + GetCornerOffset(directionOfDestination, isCornerFree, isGlancingLeft, true);
    }

    private static Vector3 GetGlancingDestination(SmallHexTile playerSmallHexTile, LargeHexTile playerLargeHexTile, SmallHexTile destination, Vector3 moveDirection)
    {
        if (!playerSmallHexTile.TryGetDirectionOfImmediateNeighbor(destination, out var directionOfDestination))
        {
            return playerSmallHexTile.ToCenterPosition();
        }

        if (playerSmallHexTile.Coordinates.IsCorner() &&
            playerLargeHexTile.CenterTile.TryGetDirectionOfImmediateNeighbor(destination, out var directionOfCliff) &&
            WorldPathFinder.IsImpassableCliff(playerLargeHexTile, playerLargeHexTile.Neighbor(directionOfCliff), PathfindingSettings))
        {
            return destination.ToCenterPosition() + GetHitboxNextToCliffOffset(directionOfCliff, directionOfDestination);
        }

        var isGlancingLeft = Vector3.SignedAngle(directionOfDestination.Forward(), moveDirection, Vector3.up) < 0;
        var adjacentHitboxDirection = isGlancingLeft ? directionOfDestination.PreviousFlat() : directionOfDestination.NextFlat();
        var isCornerFree = !IsWallOrHitbox(playerSmallHexTile.Neighbor(adjacentHitboxDirection));

        return playerSmallHexTile.ToCenterPosition() + GetCornerOffset(directionOfDestination, isCornerFree, isGlancingLeft, false);
    }

    private static Vector3 GetHitboxNextToCliffOffset(HexDirection directionOfCliff, HexDirection directionOfHitbox)
    {
        var isHitboxEast = directionOfHitbox is HexDirection.Ne or HexDirection.E or HexDirection.Se;
        var corner = isHitboxEast ? HexMetrics.GetFirstCorner(directionOfCliff, false) : HexMetrics.GetSecondCorner(directionOfCliff, false);
        var verticalNormal = isHitboxEast ? directionOfCliff.PreviousFlat().Forward() : directionOfCliff.NextFlat().Forward();
        var horizontalNormal = directionOfCliff.Forward();

        var verticalOffset = verticalNormal * PlayerRadius * 2;
        var horizontalOffset = -horizontalNormal * PlayerRadius * 2;

        return corner + verticalOffset + horizontalOffset;
    }

    private static Vector3 GetCornerOffset(HexDirection directionOfDestination, bool isFree, bool isGlancingLeft, bool isTerrain)
    {
        var pointyDirection = isFree switch
        {
            true => isGlancingLeft ? directionOfDestination.Next() : directionOfDestination.Previous(),
            false => isGlancingLeft ? directionOfDestination.Previous() : directionOfDestination.Next()
        };

        var corner = isGlancingLeft ? HexMetrics.GetFirstCorner(directionOfDestination, isTerrain) : HexMetrics.GetSecondCorner(directionOfDestination, isTerrain);
        var normal = pointyDirection.Forward();
        var offset = -normal * PlayerRadius * 2;

        return corner + offset;
    }

    private void HandleAnimationAndSendMoveRequests(FloatHexTile origin, FloatHexTile localDestination, FloatHexTile remoteDestination, float localTravelTime, float remoteTravelTime, WorldPathFinder.MoveType moveType, bool isEnd, bool pathfindOnEnd)
    {
        AnimateLocalPlayer(origin, localDestination, moveType, localTravelTime);

        if (isEnd)
        {
            if (!pathfindOnEnd)
            {
                SendFinalMoveRequest(localDestination);
                return;
            }

            if (DeployableEntity.Local == null)
            {
                LocalPlayerAction.FollowPathTo(localDestination, () => SendFinalMoveRequest(localDestination));
            }
            else
            {
                LocalPlayerAction.FollowDeployablePathTo(localDestination, DeployableEntity.Local.Description.MovementType, () => SendFinalMoveRequest(localDestination));
            }

            return;
        }

        SendThrottledMoveRequest(origin, remoteDestination, moveType, remoteTravelTime);
    }

    private static void AnimateLocalPlayer(FloatHexTile origin, FloatHexTile destination, WorldPathFinder.MoveType moveType, float travelTime)
    {
        if (DeployableEntity.Local == null && Player.Local == null)
        {
            //No local player to animate. Happens while logging out, during a region transfer, or before
            //the player entity has spawned, all windows in which hold-to-move can still be firing every frame.
            return;
        }

        var originOffsetCoordinates = origin.Coordinates.ToOffsetCoordinates();
        var destinationOffsetCoordinates = destination.Coordinates.ToOffsetCoordinates();

        var originOffsetCoordinatesFloat = new OffsetCoordinatesFloat()
        {
            X = originOffsetCoordinates.X,
            Z = originOffsetCoordinates.Z,
            Dimension = origin.Dimension,
        };

        var destinationOffsetCoordinatesFloat = new OffsetCoordinatesFloat()
        {
            X = destinationOffsetCoordinates.X,
            Z = destinationOffsetCoordinates.Z,
            Dimension = destination.Dimension,
        };

        if (DeployableEntity.Local != null)
        {
            var reducer = DeployableEntity.Local.BuildMoveReducer(moveType, originOffsetCoordinatesFloat, destinationOffsetCoordinatesFloat, travelTime);
            if (reducer == null)
            {
                return;
            }
            if (origin != destination) //Otherwise speed will be NaN
            {
                DeployableEntity.Local.InterpolateMove(reducer, originOffsetCoordinatesFloat, destinationOffsetCoordinatesFloat);
            }
            else
            {
                DeployableEntity.Local.CancelAnimation(reducer);
            }
        }
        else
        {
            var reducer = Player.Local.BuildMoveReducer(moveType, originOffsetCoordinatesFloat, destinationOffsetCoordinatesFloat, travelTime);
            if (reducer == null)
            {
                return;
            }
            if (origin != destination) //Otherwise speed will be NaN
            {
                var duration = ((Reducer.PlayerMove)reducer).Request.Duration;
                Player.Local.AnimateEvent(reducer, originOffsetCoordinatesFloat, duration);
            }
            else
            {
                Player.Local.CancelAnimation(reducer);
            }

            Player.Local.UpdateSwim();
        }
    }

    private void SendThrottledMoveRequest(FloatHexTile origin, FloatHexTile destination, WorldPathFinder.MoveType moveType, float travelTime)
    {
        if (ShouldThrottleMoveRequest)
        {
            return;
        }

        SendMoveRequest(origin, destination, moveType, false, travelTime);
        _lastSendTime = Time.time;
    }

    private static void SendFinalMoveRequest(FloatHexTile target)
    {
        SendMoveRequest(target, target, WorldPathFinder.MoveType.FinishMove, true, 0);
    }

    private static void SendMoveRequest(FloatHexTile startTile, FloatHexTile endTile, WorldPathFinder.MoveType moveType, bool isEnd, float duration)
    {
        if (!WasdController.IsMoving)
        {
            LocalPlayerAction.InitiateMoveCallback(endTile);
        }

        LastSentOrigin = startTile;
        endTile = ClampDestinationToInterior(startTile, endTile);
        if (DeployableEntity.Local != null)
        {
            DeployableEntity.Local.SendMoveRequest(startTile, endTile, moveType, isEnd, duration);
        }
        else
        {
            Player.Local.SendMoveRequest(startTile, endTile, moveType, isEnd, duration);
        }
    }

    private static FloatHexTile ClampDestinationToInterior(FloatHexTile startTile, FloatHexTile endTile)
    {
        if (startTile.Dimension == Dimensions.OVERWORLD)
        {
            return endTile; //Only clamp inside interiors
        }

        var vstart = startTile.ToCenterPositionVector2();
        var vend = endTile.ToCenterPositionVector2();
        var dir = (vend - vstart).normalized;

        //Raycast automatically stops outside interior, so we need to store last tile
        SmallHexTile lastTile = startTile.ParentSmallTile;
        Vector2 lastPos = vstart;
        if (!HexTerrain.RaycastOnGrid(vstart, vend, startTile.Dimension, (prevTile, nextTile, prevPoint, nextPoint) =>
            {
                if (!WorldPathFinder.IsInteriorTileWalkable(nextTile))
                {
                    return false;
                }

                lastTile = nextTile;
                lastPos = nextPoint;
                return true;
            }))
        {
            Vector2 newEnd;
            if (HexTerrain.TileRayIntersection(lastPos, lastPos + dir * 10, lastTile, out var intersection))
            {
                newEnd = intersection - dir * PlayerRadius;
            }
            else
            {
                newEnd = lastPos - dir * PlayerRadius;
            }

            return FloatHexTile.FromPosition(newEnd, endTile.Dimension);
        }

        return endTile;
    }

    #endregion

    #region Public Methods

    public void Move(CameraController cameraController, Vector3 mousePosition, bool isEnd)
    {
        if (LocalPlayerAction.BlockMovement || (DeployableEntity.Local == null && Player.Local.Animator.TraversalAnimator.IsPlayingBlockingTransition))
        {
            return;
        }

        cameraController.ApplyPositionWithoutSmoothing();
        var moveDirection = GetMoveDirection(cameraController, mousePosition, out var mouseTile);
        if (moveDirection == Vector3.zero)
        {
            return;
        }

        Move(moveDirection, isEnd, mouseTile, true);
    }

    public void Move(CameraController cameraController, Vector2 moveInput, bool isEnd)
    {
        if (LocalPlayerAction.BlockMovement || (DeployableEntity.Local == null && Player.Local.Animator.TraversalAnimator.IsPlayingBlockingTransition))
        {
            return;
        }

        cameraController.ApplyPositionWithoutSmoothing();
        var moveDirection = GetMoveDirection(cameraController, moveInput);

        Move(moveDirection, isEnd, null, false);
    }

    public void OnStartHolding()
    {
        var playerFloatHexTile = DeployableEntity.Local != null ? DeployableEntity.Local.LocalFloatCoordinates : Player.Local.LocalFloatCoordinates;
        LastSentOrigin = playerFloatHexTile;

        LocalPlayerAction.ClearPath();
    }

    #endregion
}
