using System;
using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public static class QuickClimbController
    {
        public static event Action<LargeHexTile?, int> NearestCliffChanged;

        private const float MaxDistanceToCliff = 2.5f;

        private static readonly List<(LargeHexTile location, int elevationDelta)> ClimbableCliffs = new(6);
        private static int _nearestCliffIndex;
        private static bool _isClimbing;
        private static bool _disableCliffUpdate;

        public static void EnableCliffUpdate(bool enabled)
        {
            _disableCliffUpdate = !enabled;
        }

        #region Private Methods

        [RuntimeInitializeOnLoadMethod]
        private static void InitializeOnLoad()
        {
            GameInitializer.OnFullyInitialized += Init;
        }

        private static void Init()
        {
            FindClimbableCliffs(Player.Local.LargeHexTileCoordinates);
            FindNearestCliff();

            Player.Local.OnPlayerLargeTileChanged += LocalPlayer_OnPlayerLargeTileChanged;
            Player.Local.OnPlayerLocalXZPositionChanged += LocalPlayer_OnXZPositionChanged;
            SpacetimeService.conn.Db.PlayerActionState.OnUpdate += PlayerActionState_OnUpdate;
        }

        private static void PlayerActionState_OnUpdate(EventContext update, PlayerActionState oldValue, PlayerActionState newValue)
        {
            if (newValue.EntityId != Player.LocalEntityId)
            {
                return;
            }

            if (!_isClimbing && newValue.ActionType == PlayerActionType.Climb)
            {
                _isClimbing = true;
                SetNearestCliffIndex(-1);
            }
            else if (_isClimbing && newValue.ActionType != PlayerActionType.Climb)
            {
                _isClimbing = false;
                FindClimbableCliffs(Player.Local.LargeHexTileCoordinates);
                FindNearestCliff();
            }
        }

        private static void LocalPlayer_OnPlayerLargeTileChanged(Player player, LargeHexTile prevTile, LargeHexTile newTile)
        {
            FindClimbableCliffs(newTile);
            SetNearestCliffIndex(-1);
            // Re-enable updates when changing large tile (either by finishing a climb or by moving in a new large tile, in case
            // the updates were blocked by a failed move
            _disableCliffUpdate = false;
        }

        private static void LocalPlayer_OnXZPositionChanged(Player player, Vector3 prevPos, Vector3 newPos)
        {
            if (_disableCliffUpdate || _isClimbing)
            {
                SetNearestCliffIndex(-1);
                return;
            }

            FindNearestCliff();
            if (HotkeysActions.IsHoldingClimb)
            {
                if (_nearestCliffIndex >= 0)
                {
                    // Check direction of mouse world position (based on player height, not actual world elevation) and see if it's a cliff that's available for climbing
                    var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    var basePlane = new Plane(Vector3.up, Player.Local.transform.position);
                    var rayIntersectsBasePlane = basePlane.Raycast(ray, out var distToBasePlane);
                    var hitPos = ray.origin + ray.direction * distToBasePlane;
                    // large tile center-to-center dir
                    var centerPoint = SmallHexTile.FromPosition(hitPos, Player.Local.FloatCoordinates.Dimension).ToCenterPosition();//.ToLargeTileCenter().ToCenterPosition();
                    var playerPoint = Player.Local.LocalFloatCoordinates.ParentSmallTile.ToCenterPosition();// ParentLargeTile.ToCenterPosition();
                    var dir = HexDirectionExtensions.DirectionOfPoint(playerPoint, centerPoint);
                    var neighbor = Player.Local.LocalFloatCoordinates.ParentLargeTile.Neighbor(dir);

                    // Adding an elevation sanity check (with local and server float coordinates precision)
                    var destinationElevation = TerrainChunks.GetElevation(neighbor);
                    if (destinationElevation != TerrainChunks.GetElevation(Player.Local.FloatCoordinates.ParentLargeTile) &&
                        destinationElevation != TerrainChunks.GetElevation(Player.Local.LocalFloatCoordinates.ParentLargeTile))
                    {
                        for (int i = 0; i < ClimbableCliffs.Count; i++)
                        {
                            if (ClimbableCliffs[i].location == neighbor)
                            {
                                SetNearestCliffIndex(i);
                                TryQuickClimb();
                                break;
                            }
                        }
                    }
                }
            }
        }

        private static void FindClimbableCliffs(LargeHexTile newTile)
        {
            ClimbableCliffs.Clear();

            foreach (var direction in HexDirectionExtensions.Flat)
            {
                var neighbor = newTile.Neighbor(direction);
                var ability = new AbilityClimb(neighbor, direction.Opposite());
                if (ability.Evaluate(out var _))
                {
                    ClimbableCliffs.Add(new ValueTuple<LargeHexTile, int>(neighbor, ability.ElevationDelta));
                }
            }
        }

        private static void FindNearestCliff()
        {
            if (_isClimbing || _disableCliffUpdate || Player.Local.Deployable != null)
            {
                SetNearestCliffIndex(-1);
                return;
            }

            var nearestCliffIndex = -1;
            var shortestDistance = float.MaxValue;

            for (var i = 0; i < ClimbableCliffs.Count; i++)
            {
                var location = ClimbableCliffs[i].location;
                var distance = Player.Local.LocalFloatCoordinates.DistanceTo(location.CenterTile);

                if (distance > MaxDistanceToCliff || distance >= shortestDistance)
                {
                    continue;
                }

                nearestCliffIndex = i;
                shortestDistance = distance;
            }

            SetNearestCliffIndex(nearestCliffIndex);
        }

        private static void SetNearestCliffIndex(int nearestCliffIndex)
        {
            if (_nearestCliffIndex == nearestCliffIndex)
            {
                return;
            }

            _nearestCliffIndex = nearestCliffIndex;

            if (nearestCliffIndex == -1)
            {
                NearestCliffChanged?.Invoke(null, 0);
                return;
            }

            var climbableCliff = ClimbableCliffs[nearestCliffIndex];
            NearestCliffChanged?.Invoke(climbableCliff.location, climbableCliff.elevationDelta);
        }

        #endregion

        #region Public Methods

        public static void TryQuickClimb()
        {
            if (_nearestCliffIndex == -1 || Player.Local.Deployable != null)
            {
                return;
            }

            var climbableCliff = ClimbableCliffs[_nearestCliffIndex];
            PlayerActionController.Shared.DisableHoldToMoveOnce();
            PlayerActionController.Shared.CancelMoveInstant();
            LocalPlayerAction.Climb(Player.Local.LargeHexTileCoordinates, climbableCliff.location, climbableCliff.elevationDelta);
        }

        #endregion
    }
}