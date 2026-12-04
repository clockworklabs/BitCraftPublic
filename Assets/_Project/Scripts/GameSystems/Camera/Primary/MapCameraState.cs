using System;
using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using lisandroct.Core.Utils;
using Motion;
using UnityEngine;
using System.Linq;

namespace BitCraft
{
    [Serializable]
    public struct MapCameraData
    {
        public float minSize;
        public float maxSize;

        public float nearPlane;
        public float farPlane;

        public float verticalOffset;

        public float initialZoom;
        public float mapDistance;

        public float zoomMultiplier;
        public float zoomPower;
        public float zoomMaxVelocity;
        public float panKeyboardMultiplier;
        public float panWasdMultiplier;
        public Vector2 panMinMaxZoomMultiplier;
        public float panPower;
        public float rotationMultiplier;
        public float rotationPower;

        public bool postProcess;
    }

    public class MapCameraState : CameraState
    {
        public event Action OnZoomed;

        private MapCameraData Data => Controller.MapData;

        public Vector3? InitialTarget { private get; set; }
        private Vector3 CenterPosition { get; set; }

        public Vector2 WorldSize;
        public Vector2 WorldOffset;

        public Vector3 WorldPosition
        {
            get
            {
                var position = Vector3.zero;
                var scaleHalf = WorldSize / 2f;
                position.x = FloatingOriginManager.Offset.Data.x + scaleHalf.x + WorldOffset.x;
                position.z = FloatingOriginManager.Offset.Data.z + scaleHalf.y + WorldOffset.y;
                return position;
            }
        }

        private float Angle { get; set; }
        private float _zoom;
        public float Zoom
        {
            get => _zoom;
            private set
            {
                if (Mathf.Approximately(_zoom, value))
                {
                    return;
                }

                _zoom = value;

                OnZoomed?.Invoke();
            }
        }

        public float Size => CalculateSize(Data, Zoom);

        private AnimationId ZoomAnimation { get; set; }
        private AnimationId PanAnimation { get; set; }

        private AnimationId ExitAnimation { get; set; }

        public static Action<float> OnUpdateAngle;

        public MapCameraState(CameraController controller) : base(controller)
        {
            SpacetimeService.OnGlobalConnect += OnConnect;
        }

        private void OnConnect(Global.DbConnection ctx, SpacetimeDB.Identity identity, string token)
        {
            ctx.Db.RegionControlInfo.OnInsert += RegionControlInfo_OnInsert;
            ctx.Db.RegionControlInfo.OnUpdate += RegionControlInfo_OnUpdate;
            ctx.Db.RegionControlInfo.OnDelete += RegionControlInfo_OnDelete;
        }

        private void RegionControlInfo_OnInsert(Global.EventContext ctx, Global.RegionControlInfo row) => CalculateWorldSize(ctx);
        private void RegionControlInfo_OnUpdate(Global.EventContext ctx, Global.RegionControlInfo oldRow, Global.RegionControlInfo newRow) => CalculateWorldSize(ctx);
        private void RegionControlInfo_OnDelete(Global.EventContext ctx, Global.RegionControlInfo row) => CalculateWorldSize(ctx);

        private void CalculateWorldSize(Global.EventContext ctx)
        {
            var worldRegionState = SpacetimeService.conn.Db.WorldRegionState.Iter().FirstOrDefault();
            if (worldRegionState == null) //When logging out, the region will no longer contain any state
            {
                return;
            }

            var regionCountSqrt = worldRegionState.RegionCountSqrt;
            var allRegions = ctx.Db.RegionControlInfo.Iter()
                .Where(r => Global.RegionControlInfo.CanTransferToRegion(r.RegionId))
                .Select(r => RegionCoordinates.FromRegionIndex(r.RegionId, regionCountSqrt))
                .ToList();
            var minX = allRegions.Min(r => r.X);
            var maxX = allRegions.Max(r => r.X);
            var minZ = allRegions.Min(r => r.Z);
            var maxZ = allRegions.Max(r => r.Z);

            var worldChunkWidth = worldRegionState.RegionWidthChunks * (maxX - minX + 1);
            var worldChunkHeight = worldRegionState.RegionHeightChunks * (maxZ - minZ + 1);
            var width = 2f * HexMetrics.TerrainInnerRadius * worldChunkWidth * TerrainChunkState.Width;
            var height = 1.5f * HexMetrics.TerrainOuterRadius * worldChunkHeight * TerrainChunkState.Height;
            WorldSize = new Vector2(width, height);

            WorldOffset = new Vector2(
                worldRegionState.RegionWidthChunks * minX * 2f * HexMetrics.TerrainInnerRadius * TerrainChunkState.Width,
                worldRegionState.RegionHeightChunks * minZ * 1.5f * HexMetrics.TerrainOuterRadius * TerrainChunkState.Height);
        }

        public override void Reset()
        {
            Zoom = Data.initialZoom;
        }

        public override Matrix4x4 TargetProjection(float aspectRatio)
        {
            return CalculateProjection(Data, aspectRatio, Size);
        }

        public override Vector3 TargetPosition()
        {
            return CalculatePosition(Data, CenterPosition);
        }

        public override Quaternion TargetRotation()
        {
            return CalculateRotation(UserPrefs.LockMinimap ? 0 : Angle);
        }
        public override Vector3 TargetPositionWithoutSmoothing()
        {
            return TargetPosition();
        }

        public override bool CanUpdateCameraPosition()
        {
            // The CameraController needs to stop updating its CameraPosition during the back-to-position animation that follows a player's displacement on map
            return ReadyToTransition;
        }

        protected override void EnterState()
        {
            UIEvents.RaiseEvent(UIEventType.MapOpen);
            Gestures.OnZoom += OnZoom;
            Gestures.OnPan += OnPan;

            ZoomAnimation.Stop();
            PanAnimation.Stop();
            ExitAnimation.Stop();

            // Target angle for Map camera is always 0
            Angle = 0;
            OnUpdateAngle?.Invoke(Angle);

            CenterPosition = InitialTarget ?? PlayerPosition;
        }

        protected override void ExitState(bool animate)
        {
            UIEvents.RaiseEvent(UIEventType.MapClose);
            Gestures.OnZoom -= OnZoom;
            Gestures.OnPan -= OnPan;

            ZoomAnimation.Stop();
            PanAnimation.Stop();
            ExitAnimation.Stop();

            if (!animate)
            {
                return;
            }

            var delta = PlayerPosition - CenterPosition;
            if (Mathf.Abs(delta.x) <= 50f && Mathf.Abs(delta.z) <= 50f)
            {
                ReadyToTransition = true;
            }
            else
            {
                var target = CalculatePosition(Data, PlayerPosition);
                ExitAnimation.Stop();
                ExitAnimation = DoMotion.Spring(() => Controller.CameraPosition, value => Controller.CameraPosition = value, target)
                    .SetSpring(new Spring(Spring.Fast)
                    {
                        sqrRestDelta = 50 * 50f,
                        sqrRestSpeed = 100 * 100f
                    })
                    .OnComplete(() =>
                    {
                        if (Player.Local == null)
                        {
                            return;
                        }

                        CenterPosition = PlayerPosition;
                        ReadyToTransition = true;
                    });
            }
        }

        public override void OnTransitionStep()
        {
            if (!Controller.ShowingMap)
            {
                var distance = Vector3.SqrMagnitude(Controller.CameraPosition - CenterPosition);
                if (distance >= Data.mapDistance)
                {
                    Controller.CameraRenderPostProcessing = Data.postProcess;
                    Controller.ShowMap(true);
                }
            }
        }

        public override void OnTransitionComplete()
        {
            Controller.ShowMapTransitionEnded(Controller.ShowingMap);
        }

        public void Center(Vector3? center)
        {
            if (Controller.Transitioning)
            {
                return;
            }

            PanAnimation.Stop();
            PanAnimation = DoMotion.Spring(GetCenter, SetCenter, center ?? PlayerPosition);
        }

        private void OnZoom(float velocity)
        {
            if (Controller.Transitioning)
            {
                return;
            }

            velocity *= Data.zoomMultiplier;

            if (Mathf.Approximately(velocity, 0f))
            {
                return;
            }

            if ((Zoom <= 0 && velocity < 0) || (Zoom >= 1 && velocity > 0))
            {
                return;
            }

            velocity = Mathf.Abs(velocity) >= Data.zoomMaxVelocity ? Data.zoomMaxVelocity * Mathf.Sign(velocity) : velocity;

            if (velocity > 0f)
            {
                velocity *= GetClosestZoomFalloffMultiplier();
            }

            //multiply on curve
            velocity *= GetVelocityMultiplierFromCurve(CameraController.Instance.MapZoomAnimationCurve);

            ZoomAnimation.Stop();
            ZoomAnimation = DoMotion.Inertia(GetZoom, SetZoom, velocity).SetBoundaries(0, 1).SetInertia(new Inertia(Inertia.Default)
            {
                power = Data.zoomPower,
                bounceInverseMass = 0f,
                restSpeed = 0.0001f,
                restDelta = 0.0001f
            });
        }

        private float GetClosestZoomFalloffMultiplier()
        {
            const float FalloffStartZoom = 0.8f;
            const float MinFalloffMultiplier = 0.2f;

            if (Zoom <= FalloffStartZoom)
            {
                return 1f;
            }

            var t = Mathf.InverseLerp(FalloffStartZoom, 1f, Zoom);
            return Mathf.Lerp(1f, MinFalloffMultiplier, t * t);
        }

        private void OnPan(Vector2 velocity, bool keyboard)
        {
            // Inverted camera should not affect map
            velocity.x *= UserPrefs.InvertedXAxis ? 1f : -1f;
            velocity.y *= UserPrefs.InvertedYAxis ? -1f : 1f;

            if (Controller.Transitioning)
            {
                return;
            }

            velocity *= Mathf.Lerp(Data.panMinMaxZoomMultiplier.x, Data.panMinMaxZoomMultiplier.y, Zoom);
            if (keyboard)
            {
                velocity *= Data.panKeyboardMultiplier;
            }

            if (Mathf.Approximately(velocity.x, 0f) && Mathf.Approximately(velocity.y, 0f))
            {
                return;
            }

            var angle = UserPrefs.LockMinimap ? 0f : Angle;
            velocity = (Quaternion.AngleAxis(angle, Vector3.up) * new Vector3(velocity.x, 0f, velocity.y)).sXZ();
            velocity *= GetVelocityMultiplierFromCurve(CameraController.Instance.MapPanAnimationCurve);

            var inertia = new Inertia(Inertia.Default)
            {
                power = Data.panPower
            };

            PanAnimation.Stop();
            PanAnimation = DoMotion.Group(
                DoMotion.Inertia(GetCenterX, SetCenterX, velocity.x).SetInertia(inertia),
                DoMotion.Inertia(GetCenterZ, SetCenterZ, velocity.y).SetInertia(inertia));
        }

        private float GetVelocityMultiplierFromCurve(AnimationCurve animationCurve)
        {
            var t = Mathf.InverseLerp(Data.minSize, Data.maxSize, Size);
            var curveVal = animationCurve.Evaluate(t);
            return curveVal;
        }

        private float GetZoom() => Zoom;

        private void SetZoom(float value)
        {
            var unclampedSize = CalculateSize(Data, value);
            var aspect = Controller.CameraAspectRatio;

            var halfMapSize = WorldSize * 0.5f;
            var maxSize = Mathf.Max(halfMapSize.x, halfMapSize.y / aspect);

            var clampedSize = Mathf.Min(unclampedSize, maxSize);
            var clampedZoom = Mathf.InverseLerp(Data.maxSize, Data.minSize, clampedSize);

            Zoom = Mathf.Clamp(clampedZoom, 0f, 1f);

            if (!Controller.Transitioning)
            {
                Controller.CameraProjection = TargetProjection(Controller.CameraAspectRatio);
            }

            //ensure camera position still valid
            SetCenterX(CenterPosition.x);
            SetCenterZ(CenterPosition.z);
        }

        private float GetAngle() => Angle;

        private void SetAngle(float value)
        {
            if (!Controller.Transitioning)
            {
                Controller.CameraRotation = TargetRotation();
            }

            Angle = value;
            OnUpdateAngle?.Invoke(value);
        }

        private Vector3 GetCenter() => CenterPosition;

        private void SetCenter(Vector3 value)
        {
            SetCenterX(value.x);
            SetCenterZ(value.z);

            var centerPosition = CenterPosition;
            centerPosition.y = value.y;
            CenterPosition = centerPosition;
        }

        private float GetCenterX() => CenterPosition.x;
        private void SetCenterX(float value)
        {
            value = CalculateCenterX(value);

            var center = CenterPosition;
            center.x = value;

            if (!Controller.Transitioning)
            {
                Controller.CameraPosition = TargetPosition();
            }

            CenterPosition = center;
        }

        private float CalculateCenterX(float value)
        {
            var size = Size;
            var aspect = Controller.CameraAspectRatio;

            var halfFrustumWidth = size * aspect;
            var halfMapSize = WorldSize * 0.5f;
            var minSize = Mathf.Min(WorldSize.x, WorldSize.y);
            var buffer = Mathf.Min(minSize * Controller.MapEdgeBufferMultiplier, Controller.MapMaxEdgeBufferSize);

            var minX = WorldPosition.x - halfMapSize.x + halfFrustumWidth - buffer;
            var maxX = WorldPosition.x + halfMapSize.x - halfFrustumWidth + buffer;

            value = Mathf.Clamp(value, minX, maxX);
            if (minX > maxX) value = (minX + maxX) / 2;
            return value;
        }

        private float GetCenterZ() => CenterPosition.z;
        private void SetCenterZ(float value)
        {
            value = CalculateCenterZ(value);

            var center = CenterPosition;
            center.z = value;

            if (!Controller.Transitioning)
            {
                Controller.CameraPosition = TargetPosition();
            }

            CenterPosition = center;
        }

        private float CalculateCenterZ(float value)
        {
            var size = Size;
            var halfFrustumHeight = size;
            var halfMapSize = WorldSize * 0.5f;

            var minSize = Mathf.Min(WorldSize.x, WorldSize.y);
            var bufferZ = Mathf.Min(minSize * Controller.MapEdgeBufferMultiplier, Controller.MapMaxEdgeBufferSize);

            var minZ = WorldPosition.z - halfMapSize.y + halfFrustumHeight - bufferZ;
            var maxZ = WorldPosition.z + halfMapSize.y - halfFrustumHeight + bufferZ;

            value = Mathf.Clamp(value, minZ, maxZ);
            if (minZ > maxZ) value = (minZ + maxZ) / 2;
            return value;
        }

        private static float CalculateSize(MapCameraData data, float zoom) =>
            Mathf.LerpUnclamped(data.minSize, data.maxSize, 1 - zoom);

        private Vector3 CalculatePosition(MapCameraData data, Vector3 centerPosition)
        {
            // note: enable if clamping is important on animated transition
            // centerPosition.x = CalculateCenterX(centerPosition.x);
            // centerPosition.z = CalculateCenterZ(centerPosition.z);
            return centerPosition + Vector3.up * data.verticalOffset;
        }

        private static Quaternion CalculateRotation(float angle)
        {
            return Quaternion.AngleAxis(angle, Vector3.up) * Quaternion.LookRotation(Vector3.down);
        }

        private Matrix4x4 CalculateProjection(MapCameraData data, float aspect, float size)
        {
            var width = size * aspect;

            var left = -width;
            var right = width;
            var bottom = -size;
            var top = size;

            return Matrix4x4.Ortho(left, right, bottom, top, data.nearPlane, data.farPlane);
        }

        public override void AddFloatingOriginOffset(Vector3 offset)
        {
            CenterPosition += offset;
        }
    }
}