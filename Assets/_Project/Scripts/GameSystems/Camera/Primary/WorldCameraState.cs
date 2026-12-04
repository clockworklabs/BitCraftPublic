using System;
using Motion;
using UnityEngine;
using BitCraft.Multiplatform;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;

namespace BitCraft
{
    [Serializable]
    public struct WorldCameraData
    {
        public float minDistance;
        public float maxDistance;

        public float fieldOfView;
        public float nearPlane;
        public float farPlane;

        public float verticalOffset;
        public float lookAtVerticalOffset;

        public float initialZoom;
        public float initialVerticalAngle;
        public float initialHorizontalAngle;
        public float mapDistance;

        public float zoomMultiplier;
        public float zoomPower;
        public float zoomMaxVelocity;
        public AnimationCurve panMultiplier;
        public float panPower;

        public float cameraFollowSharpness;
        public float autoZoomOutTime;

        public bool postProcess;

        [BoxGroup("Top-down")] public bool isTopDownMode;

        [BoxGroup("Top-down")] public float fixedVertAngleDefault;

        [BoxGroup("Top-down")] public float fixedVertAngleZoomed;

        [BoxGroup("Top-down")] public AnimationCurve zoomToVertAngle;
    }

    public class WorldCameraState : CameraState
    {
        private const float MountedAnchorVerticalOffset = 1.5f;
        private const float MountedMinDistance = 13f;

        public event Action OnRotated;
        public event Action OnZoomed;

        private WorldCameraData Data => Controller.WorldData;

        private float AnchorVerticalOffset => DeployableEntity.Local != null ? MountedAnchorVerticalOffset : 0f;
        private Vector3 PositionAnchor => PlayerPosition + Vector3.up * (Data.verticalOffset + AnchorVerticalOffset);
        private Vector3 LookAtAnchor => PlayerPosition + Vector3.up * (Data.lookAtVerticalOffset + AnchorVerticalOffset);

        public float HorizontalAngle { get; private set; }

        public float VerticalAngle { get; private set; }

        public float Zoom { get; private set; }

        private float LookAtVerticalAngleOffset { get; set; }
        private Vector3 _smoothedAnchor;

        private float MinDistance => DeployableEntity.Local != null ? MountedMinDistance : Data.minDistance;
        private float Distance => CalculateDistance(Data, Zoom, MinDistance);

        private AnimationId ZoomAnimation { get; set; }
        private AnimationId PanAnimation { get; set; }

        public WorldCameraState(CameraController controller) : base(controller) { }

        private bool LockCamera { get; set; }
        private static int _cameraColliderMask = LayerMask.GetMask("BuildingColliders", "CameraCollider");
        private RaycastHit[] _raycastHitBuffer = new RaycastHit[32];
        private bool _inCollidedState;
        private float _preCollisionZoomLevel;
        private float _autoZoomVelocity;

        private float ClampVerticalAngle(float value)
        {
            var dimensionInstance = InteriorInstanceDesc.Get(Dimensions.CurrentDimension.InteriorInstanceId);
            var min = dimensionInstance?.MinAngle ?? 0f;
            var max = dimensionInstance?.MaxAngle ?? 89f;
            return Mathf.Clamp(value, min, max);
        }

        private float ClampZoom(float value)
        {
            var dimensionInstance = InteriorInstanceDesc.Get(Dimensions.CurrentDimension.InteriorInstanceId);
            var min = dimensionInstance?.MinZoom ?? 0f;
            var max = dimensionInstance?.MaxZoom ?? 1f;
            return Mathf.Clamp(value, min, max);
        }


        public override void Reset()
        {
            _smoothedAnchor = PositionAnchor;
            ZoomAnimation.Stop();
            PanAnimation.Stop();
            LockCamera = false;
            SetVerticalAngle(Data.initialVerticalAngle);
            SetHorizontalAngle((180f + Data.initialHorizontalAngle) % 360);
            SetZoom(Data.initialZoom);
            LookAtVerticalAngleOffset = Multi.IsDesktop ? 0f : 12f;
            _inCollidedState = false;
            _autoZoomVelocity = 0;
        }

        public void LerpToReset()
        {
            ZoomAnimation.Stop();
            PanAnimation.Stop();

            LockCamera = true;
            Input.ResetInputAxes();

            ZoomAnimation = DoMotion.Tween(GetZoom, SetZoom, Data.initialZoom).SetTween(new Tween
            {
                ease = Ease.Linear,
                duration = 0.3f
            });

            var targetHorizontalAngle = (180f + Player.Local.transform.rotation.eulerAngles.y - GetHorizontalAngle() +
                                         Data.initialHorizontalAngle) % 360f;
            if (targetHorizontalAngle > 180f)
            {
                targetHorizontalAngle -= 360f;
            }

            targetHorizontalAngle = GetHorizontalAngle() + targetHorizontalAngle;
            PanAnimation = DoMotion.Group(
                DoMotion.Tween(GetVerticalAngle, SetVerticalAngle, Data.initialVerticalAngle).SetTween(new Tween
                {
                    ease = Ease.Linear,
                    duration = 0.3f
                }),
                DoMotion.Tween(GetHorizontalAngle, SetHorizontalAngle, targetHorizontalAngle).SetTween(new Tween
                {
                    ease = Ease.Linear,
                    duration = 0.3f
                })).OnComplete(() => LockCamera = false);
            LookAtVerticalAngleOffset = Multi.IsDesktop ? 0f : 12f;
            _inCollidedState = false;
            _autoZoomVelocity = 0;
        }

        public override void SnapPositionRotation()
        {
            _smoothedAnchor = LookAtAnchor;
        }

        public override Matrix4x4 TargetProjection(float aspectRatio)
        {
            return CalculateProjection(Data, aspectRatio);
        }

        public override Vector3 TargetPosition()
        {
            if (Data.isTopDownMode)
                VerticalAngle = Mathf.Lerp(Data.fixedVertAngleDefault, Data.fixedVertAngleZoomed,
                    Data.zoomToVertAngle.Evaluate(Zoom));

            return CalculatePosition(_smoothedAnchor, Distance, VerticalAngle, HorizontalAngle);
        }

        public override Quaternion TargetRotation()
        {
            return CalculateRotation(_smoothedAnchor, TargetPosition(), LookAtVerticalAngleOffset);
        }

        public override Vector3 TargetPositionWithoutSmoothing()
        {
            return CalculatePosition(PositionAnchor, Distance, VerticalAngle, HorizontalAngle);
        }

        public void ForceTarget(float zoom, float horizontalAngle, float verticalAngle)
        {
            SetZoom(zoom);
            SetVerticalAngle(verticalAngle);
            SetHorizontalAngle(horizontalAngle);
        }

        protected override void EnterState()
        {
            Gestures.OnZoom += OnZoom;
            Gestures.OnPan += OnPan;
            Dimensions.OnAfterDimensionChanged += OnDimensionChanged;

            // When entering this mode (from the map or anywhere), we need to use the most recent player position
            _smoothedAnchor = PositionAnchor;
        }

        protected override void ExitState(bool animate)
        {
            Gestures.OnZoom -= OnZoom;
            Gestures.OnPan -= OnPan;
            Dimensions.OnAfterDimensionChanged -= OnDimensionChanged;

            ZoomAnimation.Stop();
            PanAnimation.Stop();

            ReadyToTransition = true;
        }

        public override void OnTransitionStep()
        {
            if (!Controller.ShowingMap)
            {
                return;
            }

            var distance = Vector3.SqrMagnitude(Controller.CameraPosition - PlayerPosition);
            if (distance <= Data.mapDistance)
            {
                Controller.CameraRenderPostProcessing = Data.postProcess;
                Controller.ShowMap(false);
            }
        }

        public override void OnTransitionComplete()
        {
            Controller.ShowMapTransitionEnded(Controller.ShowingMap);
        }

        public override bool CanUpdateCameraPosition()
        {
            return true;
        }

        public override void Update()
        {
            _smoothedAnchor = Vector3.Lerp(_smoothedAnchor, LookAtAnchor,
                1.0f - Mathf.Exp(-Data.cameraFollowSharpness * Time.deltaTime));

            if (_inCollidedState)
            {
                AutoZoomOut();
            }
            else
            {
                DoCollisionChecks();
            }
        }

        private void DoCollisionChecks()
        {
            var camPos = Controller.CameraPosition;
            var oldZoom = Zoom;

            // Collision checks
            var coordinates = FloatHexTile.FromPosition(camPos, Dimensions.CurrentDimension.DimensionId);
            var cellPosition = TerrainChunks.Position(coordinates, true);
            var isUnderTerrain = cellPosition.y >= camPos.y;

            var isInsideObject = UserPrefs.CameraObjectCollision && IsInsideObject(camPos);

            if (isUnderTerrain || isInsideObject)
            {
                _inCollidedState = true;

                ResolveCameraCollision(camPos);
                Controller.CameraPosition = TargetPosition();
                _preCollisionZoomLevel = oldZoom;
                _autoZoomVelocity = 0;
                ZoomAnimation.Stop();
            }
        }

        private void AutoZoomOut()
        {
            var camPos = Controller.CameraPosition;

            var oldZoom = Zoom;
            ResolveCameraCollision(camPos);

            var zoomedOut = Zoom < oldZoom;
            if (zoomedOut)
            {
                // Smoother zoom out, as opposed to snapping it to its target.
                Zoom = Mathf.SmoothDamp(oldZoom, Zoom, ref _autoZoomVelocity, Data.autoZoomOutTime);
            }

            if (Zoom < _preCollisionZoomLevel)
            {
                Zoom = _preCollisionZoomLevel;
                _inCollidedState = false;
            }

            Controller.CameraPosition = TargetPosition();
        }

        private void OnDimensionChanged(DimensionDescriptionState previousDimension,
            DimensionDescriptionState nextDimension)
        {
            _smoothedAnchor = PositionAnchor;
            SetZoom(Zoom);
            SetVerticalAngle(VerticalAngle);
        }

        private void OnZoom(float velocity)
        {
            if (Controller.Transitioning)
            {
                return;
            }

            if (LockCamera)
            {
                return;
            }

            if (Zoom <= 0 && velocity < 0 || Zoom >= 1 && velocity > 0)
            {
                return;
            }

            velocity *= Data.zoomMultiplier;

            if (Zoom <= 0.5f && velocity < 0 || Zoom >= 0.5f && velocity > 0)
            {
                velocity *= Mathf.Pow((Mathf.Sin(Zoom * Mathf.PI * 2 - Mathf.PI * 0.5f) + 1) * 0.5f, 0.2f);
            }

            if (Mathf.Approximately(velocity, 0f))
            {
                return;
            }

            if (!new InertiaAnimationId(ZoomAnimation).GetVelocity(out var currentVelocity))
            {
                currentVelocity = 0;
            }

            velocity += currentVelocity;

            velocity = Mathf.Abs(velocity) >= Data.zoomMaxVelocity
                ? Data.zoomMaxVelocity * Mathf.Sign(velocity)
                : velocity;

            _inCollidedState = false;
            ZoomAnimation.Stop();
            ZoomAnimation = DoMotion.Inertia(GetZoom, SetZoom, velocity).SetBoundaries(0, 1)
                .SetInertia(new Inertia(Inertia.Default) { power = Data.zoomPower, bounceInverseMass = 0f });

            OnZoomed?.Invoke();
        }

        private void OnPan(Vector2 velocity, bool keyboard)
        {
            if (Controller.Transitioning)
            {
                return;
            }

            if (LockCamera)
            {
                return;
            }

            velocity *= Data.panMultiplier.Evaluate(UserPrefs.CameraPanSensitivity);

            if (Mathf.Approximately(velocity.x, 0f) && Mathf.Approximately(velocity.y, 0f))
            {
                return;
            }

            if (Data.isTopDownMode)
            {
                SetZoom(Zoom + velocity.y * 0.003f * Time.deltaTime);
                velocity.y = 0;
            }

            if (UserPrefs.CameraPanSmoothing.Value)
            {
                var inertia = new Inertia(Inertia.Default) { power = Data.panPower, bounceInverseMass = 0f };
                PanAnimation.Stop();
                PanAnimation = DoMotion.Group(
                    DoMotion.Inertia(GetHorizontalAngle, SetHorizontalAngle, velocity.x).SetInertia(inertia),
                    DoMotion.Inertia(GetVerticalAngle, SetVerticalAngle, velocity.y).SetBoundaries(0, 89)
                        .SetInertia(inertia));
            }
            else
            {
                SetHorizontalAngle(GetHorizontalAngle() + velocity.x * Data.panPower);
                SetVerticalAngle(GetVerticalAngle() + velocity.y * Data.panPower);
            }

            OnRotated?.Invoke();
        }

        private float GetZoom() => Zoom;

        private void SetZoom(float value)
        {
            if (Player.Local == null)
            {
                return;
            }

            Zoom = ClampZoom(value);

            Controller.CameraPosition = TargetPosition();
            Controller.CameraRotation = TargetRotation();
        }

        public float GetHorizontalAngle() => HorizontalAngle;

        private void SetHorizontalAngle(float value)
        {
            if (Player.Local == null)
            {
                return;
            }

            HorizontalAngle = value;

            Controller.CameraPosition = TargetPosition();
            Controller.CameraRotation = TargetRotation();
        }

        private float GetVerticalAngle() => VerticalAngle;

        private void SetVerticalAngle(float value)
        {
            if (Player.Local == null)
            {
                return;
            }

            // TODO: This fixes a symptom and not the problem, we shouldn't get getting nan here at all.
            if (float.IsNaN(value))
            {
                // The NaN comes from a NaN velocity in the clockworklabs inertia module, probably on the Zeta calculation.
                // It is very hard to reproduce, so for now we will just kill the buggy panning animation.
                PanAnimation.Stop();
                return;
            }

            VerticalAngle = ClampVerticalAngle(value);

            Controller.CameraPosition = TargetPosition();
            Controller.CameraRotation = TargetRotation();
        }

        private float GetTerrainRaycastZoom(Vector3 badPosition)
        {
            var toCam = badPosition - _smoothedAnchor;
            var raycastDist = Data.maxDistance;
            var ray = new Ray(_smoothedAnchor, toCam.normalized);

            var groundHit = MainSceneController.Shared.Raycast(ray, out var raycastResult, maxDist: raycastDist);
            if (!groundHit)
            {
                return 0;
            }

            var newDist = raycastResult.DistanceToHit - 0.1f;

            return 1.0f - Mathf.InverseLerp(MinDistance, Data.maxDistance, newDist);
        }

        private float GetObjectRaycastZoom(Vector3 badPosition)
        {
            var toCam = badPosition - _smoothedAnchor;
            var raycastDist = Data.maxDistance;
            var ray = new Ray(_smoothedAnchor, toCam.normalized);

            if (!Physics.Raycast(ray, out var hit, raycastDist, _cameraColliderMask))
            {
                return 0;
            }

            var newDist = hit.distance - 0.1f;

            return 1.0f - Mathf.InverseLerp(MinDistance, Data.maxDistance, newDist);
        }

        private void ResolveCameraCollision(Vector3 badPosition)
        {
            LockCamera = false;
            Zoom = Mathf.Max(GetTerrainRaycastZoom(badPosition), GetObjectRaycastZoom(badPosition));
        }

        private static float CalculateDistance(WorldCameraData data, float zoom, float minDistance) =>
            Mathf.LerpUnclamped(minDistance, data.maxDistance, 1 - zoom);

        private static Vector3 CalculatePosition(Vector3 anchor, float distance, float verticalAngle, float horizontalAngle)
        {
            var direction = Vector3.forward * distance;
            var rotation = Quaternion.AngleAxis(horizontalAngle, Vector3.up) * Quaternion.AngleAxis(-verticalAngle, Vector3.right);

            return anchor + rotation * direction;
        }

        private static Quaternion CalculateRotation(Vector3 anchor, Vector3 cameraPosition, float verticalAngleOffset)
        {
            var forward = anchor - cameraPosition;
            var rotationAxis = Vector3.Cross(forward, Vector3.up).normalized;
            forward = Quaternion.AngleAxis(verticalAngleOffset, rotationAxis) * forward;
            return Quaternion.LookRotation(forward, Vector3.up);
        }

        private static Matrix4x4 CalculateProjection(WorldCameraData data, float aspectRatio) =>
            Matrix4x4.Perspective(data.fieldOfView, aspectRatio, data.nearPlane, data.farPlane);

        public override void AddFloatingOriginOffset(Vector3 offset)
        {
            _smoothedAnchor += offset;
        }

        private bool IsInsideObject(Vector3 camPos)
        {
            var toPlayer = _smoothedAnchor - camPos;
            var raycastDist = toPlayer.magnitude;
            var toPlayerDir = toPlayer / raycastDist;
            var toPlayerRay = new Ray(camPos, toPlayerDir);
            var toCamRay = new Ray(_smoothedAnchor, -toPlayerDir);

            var toPlayerHitCount = Physics.RaycastNonAlloc(toPlayerRay, _raycastHitBuffer, raycastDist, _cameraColliderMask);
            var toCamHitCount = Physics.RaycastNonAlloc(toCamRay, _raycastHitBuffer, raycastDist, _cameraColliderMask);

            return
                toCamHitCount > 0 &&
                toPlayerHitCount !=
                toCamHitCount; // If there's an unequal number of hits, then the camera's inside an object.
        }
    }
}