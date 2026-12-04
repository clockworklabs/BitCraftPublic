using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using lisandroct.Core.Utils;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using BitCraft.VFX;
using Sappy;

namespace BitCraft.Onboarding
{
    public partial class Companion : MonoBehaviour, IOutline, IEntity
    {
        public ulong EntityId { get; }

        [SerializeField]
        private Transform _model;
        private Transform Model => _model;

        [SerializeField]
        private GameObject _glow;
        private GameObject Glow => _glow;

        [SerializeField]
        private VfxNode spawnVfx;

        [SerializeField]
        private VfxNode despawnVfx;

        public static event Action<Vector3> OnPoofIn;
        public static event Action<Vector3> OnPoofOut;

        private SmallHexTile TargetCoordinates { get; set; }

        private static Companion Shared { get; set; }

        public static bool Active => Shared != null && Shared.gameObject.activeSelf;
        public static Transform Transform => Shared == null ? null : Shared.transform;

        private Renderer[] _renderers;
        private Vector3 _lastPlayerPosition;
        private bool _isMoving;
        private bool _isFollowing;
        private Vector3 _moveTarget;
        private bool _highlightAfterMove;
        private Vector3 _velocity;
        private float _accelerationTime;

        private const float MaxSpeed = 80.0f;
        private const float TooCloseFollowDist = 5.0f;
        private const float TooCloseFollowDistSq = TooCloseFollowDist * TooCloseFollowDist;
        private const float TooFarFollowDist = 16.0f;
        private const float TooFarFollowDistSq = TooFarFollowDist * TooFarFollowDist;
        private const float FastAccelerationTime = 0.25f;
        private const float SlowAccelerationTime = 0.9f;

        public static bool FollowPlayer() =>
            Shared != null && Shared.FollowPlayerInternal();

        public static bool MoveTo(SmallHexTile coordinates, bool fast = false, bool highlight = false, bool blockingAllowed = false) =>
            Shared != null && Shared.MoveToSmallTile(coordinates, fast, highlight, blockingAllowed);
        public static void SetMessage(string text) => SetMessage(text, -1);
        public static void SetMessage(string text, float duration)
        {
            if (!Active)
            {
                FollowPlayer();
            }

            ChatBubbles.Show(Transform, text, duration);
        }

        public static bool GetTargetCoordinates(out SmallHexTile coordinates)
        {
            if (!Active)
            {
                coordinates = new SmallHexTile();
                return false;
            }

            coordinates = Shared.TargetCoordinates;
            return !Shared._isFollowing;
        }

        public static float GetSpeedFactor()
        {
            return Mathf.Clamp01(Shared._velocity.magnitude / MaxSpeed);
        }

        public static void DisableGlow()
        {
            Shared.Glow.SetActive(false);
        }

        private void Awake()
        {
            if (Shared != null)
            {
                return;
            }

            Shared = this;

            _renderers = GetComponentsInChildren<Renderer>(true);
            gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            var localPlayer = Player.Local;
            if (localPlayer != null)
            {
                localPlayer.PlayerMoved.Add(Sappy.OnPlayerMove);
                Dimensions.OnAfterDimensionChanged += OnDimensionChanged;
                FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
            }
        }

        private void Update()
        {
            if (Player.Local == null)
            {
                return;
            }

            FacePlayer();

            if (!_isMoving)
            {
                return;
            }

            var pos = transform.position;
            transform.position = Vector3.SmoothDamp(pos, _moveTarget, ref _velocity, _accelerationTime, MaxSpeed);

            var atDestination = (pos - _moveTarget).sqrMagnitude < 0.1f;
            if (atDestination)
            {
                _isMoving = false;
                if (_highlightAfterMove)
                {
                    Glow.SetActive(true);
                    _highlightAfterMove = false;
                }
            }
        }

        private void OnDisable()
        {
            var localPlayer = Player.Local;
            if (localPlayer != null)
            {
                localPlayer.PlayerMoved.Remove(Sappy.OnPlayerMove);
            }
            Dimensions.OnAfterDimensionChanged -= OnDimensionChanged;
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
            Glow.SetActive(false);

            _isMoving = false;
            _isFollowing = false;
            _velocity = Vector3.zero;
        }

        public static void Hide()
        {
            if (Shared == null)
            {
                return;
            }

            Shared.DespawnWisp();
        }

        public Renderer[] GetRenderers()
        {
            return _renderers;
        }

        public bool OutlineRendersThroughGeometry => false;

        private void SpawnWispAt(Vector3 pos)
        {
            if (gameObject.activeSelf)
            {
                return;
            }

            gameObject.transform.position = pos;
            gameObject.SetActive(true);
            Vfx.PlayOneShot(spawnVfx.vfx, spawnVfx.location.position, gameObject);
            OnPoofIn?.Invoke(spawnVfx.location.position);
        }

        private void DespawnWisp()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            Vfx.PlayOneShot(despawnVfx.vfx, despawnVfx.location.position, gameObject);
            OnPoofOut?.Invoke(despawnVfx.location.position);
            gameObject.SetActive(false);
        }

        private bool FollowPlayerInternal()
        {
            if (_isFollowing)
            {
                return true;
            }

            var target = CalculateNewFollowPoint();
            if (target == null)
            {
                return false;
            }

            var targetVal = target.Value;
            if (!gameObject.activeSelf)
            {
                SpawnWispAt(targetVal);
            }
            else
            {
                MoveToVector(targetVal, SlowAccelerationTime);
            }

            Glow.SetActive(false);

            _isFollowing = true;
            return true;
        }

        private Vector3? CalculateNewFollowPoint(bool blockingAllowed = false)
        {
            var playerPos = Player.Local.transform.position;
            var toCompanion = gameObject.activeSelf
                ? (transform.position - playerPos).sX0Z()
                : Player.Local.transform.forward.sX0Z();
            toCompanion.Normalize();

            var followPoint = playerPos + toCompanion * (TooCloseFollowDist + 1);
            var searchCenter = SmallHexTile.FromPosition(followPoint, Player.Local.Dimension);

            foreach (var sampleSmallTile in SmallHexTile.CoordinatesInRadius(searchCenter, 4))
            {
                if (IsValidTileForWispFollow(sampleSmallTile, blockingAllowed))
                {
                    followPoint = TerrainChunks.Position(sampleSmallTile);
                    return followPoint;
                }
            }

            return null;
        }

        private bool IsValidTileForWispFollow(SmallHexTile tile, bool blockingAllowed)
        {
            if (tile.IsCorner)
            {
                return false;
            }

            var playerPos = Player.Local.transform.position.sXZ();
            var tilePos = tile.ToCenterPositionVector2();
            var sqDist = (playerPos - tilePos).sqrMagnitude;
            if (sqDist is > TooFarFollowDistSq or < TooCloseFollowDistSq)
            {
                return false;
            }

            if (!blockingAllowed && FootprintTileState.IsHitbox(tile))
            {
                return false;
            }

            return true;
        }

        private bool MoveToSmallTile(SmallHexTile coordinates, bool fast = false, bool highlight = false, bool blockingAllowed = false)
        {
            _isFollowing = false;

            var building = BuildingState.GetBuildingState(coordinates);
            if (building != null)
            {
                return false;
            }

            if (!blockingAllowed)
            {
                if (FootprintTileState.IsHitbox(coordinates))
                {
                    return false;
                }
            }

            var target = TerrainChunks.CornerTilePositionMax(coordinates);

            _highlightAfterMove = highlight;

            if (!gameObject.activeSelf)
            {
                SpawnWispAt(target);
            }
            else
            {
                MoveToVector(target, fast ? FastAccelerationTime : SlowAccelerationTime);
            }

            TargetCoordinates = coordinates;

            return true;
        }

        private void MoveToVector(Vector3 target, float accelerationTime)
        {
            _isMoving = true;
            _moveTarget = target;
            _accelerationTime = accelerationTime;
            Glow.SetActive(false);
        }

        [SapTarget]
        private void OnPlayerMove()
        {
            var playerPosition = Player.Local.transform.position;
            if ((_lastPlayerPosition - playerPosition).sqrMagnitude < 0.001f)
            {
                return;
            }
            _lastPlayerPosition = playerPosition;

            var pos = transform.position;
            var sqDistToPlayer = (playerPosition - pos).sX0Z().sqrMagnitude;

            if (_isFollowing)
            {
                var tooFar = sqDistToPlayer > TooFarFollowDistSq;
                var tooClose = sqDistToPlayer < TooCloseFollowDistSq;
                if (tooFar || tooClose)
                {
                    var newPos = CalculateNewFollowPoint();
                    if (newPos != null)
                    {
                        MoveToVector(newPos.Value, tooClose ? FastAccelerationTime : SlowAccelerationTime);
                    }
                }
            }

            FacePlayer();
        }

        private void FacePlayer()
        {
            var lookAt = (Player.Local.transform.position - Model.position).sX0Z();
            if (Mathf.Approximately(lookAt.x, 0f) && Mathf.Approximately(lookAt.z, 0f))
            {
                return;
            }

            var target = Quaternion.LookRotation(lookAt, Vector3.up);

            Model.rotation = target;
        }

        private void OnDimensionChanged(DimensionDescriptionState sourcedimension, DimensionDescriptionState targetdimension)
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            if (!_isFollowing)
            {
                return;
            }

            var playerTransform = Player.Local.transform;

            if (targetdimension.DimensionType == DimensionType.Overworld)
            {
                transform.position = playerTransform.position + playerTransform.forward * (TooCloseFollowDist + 1);
            }
            else
            {
                // It seems like interiors generally extend in the +z direction, spawn wisp there so that he doesn't spawn in a wall (hacky!)
                transform.position = playerTransform.position + Vector3.forward * (TooCloseFollowDist + 1);
            }

            MoveToVector(transform.position, 0f);
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            transform.position += offsetDelta;
        }
    }
}