using System;
using System.Collections;
using BitCraft.Spacetime;
using Motion;
using Motion.Utils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using BitCraft.GameSystems.AssetManagement;
using Cinemachine.Utility;
using Sappy;

namespace BitCraft
{
    public partial class CameraController : MonoBehaviour
    {
        public event Action<bool> OnMap;

        public const float TransitionDuration = 1f;
        private static readonly Tween TransitionTween = new()
        {
            duration = TransitionDuration,
            ease = Ease.Quart
        };

        public static CameraController Instance { get; private set; }
        private Transform playerTransform => Player.Local.transform;
        public CapsuleCollider occlusionCollider;

        public event Action OnReset;
        public event Action OnRotated;
        private void Rotated() => OnRotated?.Invoke();
        public event Action OnZoomed;
        private void Zoomed() => OnZoomed?.Invoke();
        public event Action<bool, bool> OnShowMapChanged;
        private void ShowMapChanged(bool showing, bool transitioning) => OnShowMapChanged?.Invoke(showing, transitioning);
        public event Action OnMoved;
        public Volume GlobalVolume;
        public void Moved() => OnMoved?.Invoke();

        public float MapZoom => MapCamera.Zoom;
        public float MapSize => MapCamera.Size;

        [SerializeField]
        private CameraGestures _gestures;
        public CameraGestures Gestures => _gestures;

        [SerializeField]
        private Camera _camera;
        public Camera Camera => _camera;

        [field: SerializeField]
        public Camera FootprintCamera { get; private set; }

        [SerializeField]
        private LayerMask _worldMask;
        private LayerMask WorldMask => _worldMask;

        [SerializeField]
        private LayerMask _mapMask;
        public LayerMask MapMask => _mapMask;

        [SerializeField]
        private WorldCameraData _worldData = new WorldCameraData
        {
            minDistance = 3.5f,
            maxDistance = 60f,
            fieldOfView = 60,
            nearPlane = 0.3f,
            farPlane = 12000,
            verticalOffset = 1f,
            lookAtVerticalOffset = 3f
        };
        public WorldCameraData WorldData => _worldData;

        [SerializeField]
        private MapCameraData _mapData = new MapCameraData
        {
            minSize = 100f,
            maxSize = 2500,
            nearPlane = 0.3f,
            farPlane = 12000,
            verticalOffset = 200
        };
        public MapCameraData MapData => _mapData;

        public Vector3 CameraPosition
        {
            get => transform.position;
            set
            {
                transform.position = value;
                ShakeCurOffset = Vector3.zero;
                UpdateShake();

                Moved();
            }
        }

        public void ForcePosition(float zoom, float horizontalAngle, float verticalAngle)
        {
            WorldCamera.ForceTarget(zoom, horizontalAngle, verticalAngle);
            SnapTo(WorldCamera);
        }

        public float WorldZoom => WorldCamera.Zoom;
        public float WorldHorizontalAngle => WorldCamera.HorizontalAngle;
        public float WorldVerticalAngle => WorldCamera.VerticalAngle;

        public Quaternion CameraRotation
        {
            get => transform.rotation;
            set
            {
                transform.rotation = value;

                Moved();
            }
        }
        public Matrix4x4 CameraProjection
        {
            get => Camera.projectionMatrix;
            set
            {
                Camera.projectionMatrix = value;

                Moved();
            }
        }
        public float CameraAspectRatio => Camera.aspect;
        public Vector3 CameraRight => transform.right;
        public bool CameraRenderPostProcessing
        {
            get => Camera.GetUniversalAdditionalCameraData().renderPostProcessing;
            set => Camera.GetUniversalAdditionalCameraData().renderPostProcessing = value;
        }

        private WorldCameraState WorldCamera { get; set; }
        private MapCameraState MapCamera { get; set; }

        public float WorldCameraAngle => WorldCamera.GetHorizontalAngle();

        private CameraState Prev { get; set; }
        private CameraState Current { get; set; }

        private bool _showingMap;
        public bool ShowingMap
        {
            get => _showingMap;
            private set
            {
                _showingMap = value;
                OnMap?.Invoke(value);
            }
        }

        private float TransitionT { get; set; }
        private AnimationId TransitionAnimation { get; set; }

        public bool Transitioning { get; private set; }

        Vector3 ShakeCurOffset = Vector3.zero;
        Vector3 ShakePrevOffset = Vector3.zero;
        Vector3 ShakeNextOffset = Vector3.zero;
        float ShakeTransitionTimestamp;
        public float ShakeFrequency = 0.1f;
        public float ShakeMagnitude = 0.1f;

        private bool _isActive = true;
        public bool IsActive => _isActive;

        public Volume GamePostProcessingVolume;

        public AnimationCurve MapPanAnimationCurve;
        public AnimationCurve MapZoomAnimationCurve;
        public float MapEdgeBufferMultiplier = .25f;
        public float MapMaxEdgeBufferSize = 100f;

        private void Awake()
        {
            Instance = this;
            UserPrefs.Brightness.ValueChanged += OnBrightnessValueChanged;
            SetBrightnessValue(UserPrefs.Brightness);
        }

        private void SetBrightnessValue(float value)
        {
            var baseExposure = 0.2f; // default or base value already set in the volume
            if (GlobalVolume.profile.TryGet<ColorAdjustments>(out var colorAdjustment))
            {
                colorAdjustment.postExposure.value = baseExposure + (value - 0.5f) * 1.5f;
            }
        }

        private void OnBrightnessValueChanged(float value)
        {
            SetBrightnessValue(value);
        }

        private void Start()
        {
            WorldCamera = new WorldCameraState(this);
            MapCamera = new MapCameraState(this);

            WorldCamera.OnRotated += Rotated;
            WorldCamera.OnZoomed += Zoomed;
            MapCamera.OnZoomed += Zoomed;

            PlayerSignInHandler.SignedIn += OnPlayerSignedIn;
            PlayerSignOutHandler.SignedOut += OnPlayerSignedOut;

            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
        }

        public void ApplyPositionWithoutSmoothing()
        {
            if (Current == null || Transitioning)
            {
                return;
            }

            CameraPosition = Current.TargetPositionWithoutSmoothing();
        }

        private void LateUpdate()
        {
            if (!IsActive) return;

            if (Current == null || !Current.HasPlayerAnchor)
            {
                return;
            }

            if (Transitioning && Current is not WorldCameraState)
            {
                return;
            }

            Current.Update();

            if (Current.CanUpdateCameraPosition())
            {
                CameraPosition = Current.TargetPosition();

                // Checking for IsNaN here because we are getting the following error:
                //
                // "Infinity or NaN floating point numbers appear when calculating the transform matrix for a Collider."
                //
                // We are not sure what is causing it yet.
                if (playerTransform.position.IsNaN() || transform.position.IsNaN())
                {
                    if (playerTransform.position.IsNaN())
                    {
                        var location = MobileEntityState.Get(Player.LocalEntityId)?.Location ?? new FloatHexTile(0, 0, Dimensions.OVERWORLD);
                        var elevation = TerrainChunks.GetElevation(location.ParentSmallTile);
                        var position = location.ToCenterPosition(elevation);

                        Log.Error($"NaN transform found in setting occlusion collider. Player transform: {playerTransform.position}");
                        Log.Error($"Manually resetting player transform position to: {position}");
                        Player.Local.transform.position = position;
                    }
                    else
                    {
                        Log.Error($"NaN transform found in setting occlusion collider. collider transform: {transform.position}");
                    }
                    return;
                }

                // Also update occlusion collider
                if (playerTransform != null)
                {
                    // Calculate the distance between player and camera
                    float distance = Vector3.Distance(playerTransform.position, transform.position);
                    float ratio = Mathf.Clamp01(distance / 100f);
                    occlusionCollider.height = ratio * 75f;
                    Vector3 currentCenter = occlusionCollider.center;
                    currentCenter.z = (ratio * 50f) - (ratio * 25f);
                    occlusionCollider.center = currentCenter;
                }
                else
                {
                    Log.Error("Player.Local is null. Make sure they are properly set in your game.");
                }
            }
        }

        private void OnDestroy()
        {
            WorldCamera.OnRotated -= Rotated;
            WorldCamera.OnZoomed -= Zoomed;
            MapCamera.OnZoomed -= Zoomed;

            PlayerSignInHandler.SignedIn -= OnPlayerSignedIn;
            PlayerSignOutHandler.SignedOut -= OnPlayerSignedOut;

            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
        }

        //This should be called from update or something, but the way we have player forcing camera updates in LateUpdate this is the best option
        private void UpdateShake()
        {
            if (!ShouldShake())
            {
                transform.position -= ShakeCurOffset;
                ShakeCurOffset = Vector3.zero;
                ShakePrevOffset = Vector3.zero;
            }
            else
            {
                ShakeTransitionTimestamp -= Time.deltaTime;
                var offsetNext = Vector3.Lerp(ShakePrevOffset, ShakeNextOffset, 1f - ShakeTransitionTimestamp / ShakeFrequency);
                offsetNext = transform.TransformDirection(offsetNext);
                transform.position += offsetNext - ShakeCurOffset;
                ShakeCurOffset = offsetNext;
                if (ShakeTransitionTimestamp <= 0)
                {
                    ShakeTransitionTimestamp = ShakeFrequency;
                    ShakePrevOffset = ShakeNextOffset;
                    ShakeNextOffset = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f).normalized * ShakeMagnitude;
                }
            }
        }

        private bool ShouldShake()
        {
            if (UserPrefs.ReduceMotion)
            {
                return false;
            }

            var dim = Dimensions.CurrentDimension;
            if (dim == null)
            {
                return false;
            }
            var curTime = ServerTime.CurrentTime;
            return (long)dim.CollapseTimestamp - curTime > 0;
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera cam)
        {
            if (Current != null && cam == Camera && !Transitioning)
            {
                CameraProjection = Current.TargetProjection(Camera.aspect);
            }
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            Current.AddFloatingOriginOffset(offsetDelta);
        }

        private void OnPlayerSignedIn()
        {
            WorldCamera.Reset();
            MapCamera.Reset();

            ShowMap(false);
            SnapTo(WorldCamera);
        }

        private void OnPlayerSignedOut()
        {
            SnapTo(WorldCamera);
        }

        public void ToggleMap() => ToggleMap(UserPrefs.AnimateMapTransition);
        public void ToggleMap(bool animate)
        {
            if (ShowingMap)
            {
                GoToWorld(animate);
            }
            else
            {
                GoToMap(animate);
            }
        }

        public void GoToWorld() => GoToWorld(UserPrefs.AnimateMapTransition);

        public void GoToWorld(bool animate)
        {
            if (animate)
            {
                GoTo(WorldCamera);
            }
            else
            {
                SnapTo(WorldCamera);
            }
        }

        public void GoToMap(SmallHexTile center, Vector3? offset = null) => GoToMap(UserPrefs.AnimateMapTransition, center, offset);
        public void GoToMap(bool animate, SmallHexTile center, Vector3? offset = null) => GoToMap(animate, center.ToCenterPosition(TerrainChunks.GetElevation(center)) + (offset ?? Vector3.zero));
        public void GoToMap(Vector3? center = null) => GoToMap(UserPrefs.AnimateMapTransition, center);
        public void GoToMap(bool animate, Vector3? center = null)
        {
            if (CameraManager.DisableMap) return;

            if (ShowingMap)
            {
                MapCamera.Center(center);
            }
            else
            {
                MapCamera.InitialTarget = center;
                if (animate)
                {
                    GoTo(MapCamera);
                }
                else
                {
                    SnapTo(MapCamera);
                }
            }
        }
        public void CutToWorld() => CutTo(WorldCamera);

        private void SnapTo(CameraState state)
        {
            if (state == null)
            {
                return;
            }

            Prev = Current;
            Current = state;

            transform.eulerAngles = Vector3.zero;
            TransitionT = 0;
            TransitionAnimation.Stop(true);

            Prev?.Exit(false);
            Current.Enter();

            CameraPosition = Current.TargetPosition();
            CameraRotation = Current.TargetRotation();
            CameraProjection = Current.TargetProjection(Camera.aspect);
            Current.OnTransitionStep();
            Current.OnTransitionComplete();

            Moved();
            Zoomed();
        }

        private void CutTo(CameraState state)
        {
            SnapTo(state);
            state.SnapPositionRotation();
        }

        private void GoTo(CameraState state)
        {
            if (Current == state)
            {
                return;
            }

            StartCoroutine(TransitionTo(state));
        }

        private IEnumerator TransitionTo(CameraState state)
        {
            if (Transitioning)
            {
                yield break;
            }

            if (Current != null && !Current.ReadyToTransition)
            {
                yield break;
            }

            Current?.Exit(true);

            while (Current != null && !Current.ReadyToTransition)
            {
                yield return null;
            }

            Prev = Current;
            Current = state;

            if (Current == null)
            {
                yield break;
            }

            Transitioning = Prev != null;

            Current.Enter();

            if (!Transitioning)
            {
                yield break;
            }

            TransitionT = 0;

            TransitionAnimation.Stop();
            TransitionAnimation = DoMotion.Tween(Sappy.GetTransitionT, Sappy.SetTransitionT, 1)
                .SetTween(TransitionTween)
                .OnStep(Sappy.OnTransitionStep)
                .OnComplete(Sappy.OnTransitionComplete);
        }

        [SapTarget]
        private float GetTransitionT() => TransitionT;
        [SapTarget]
        private void SetTransitionT(float v) => TransitionT = v;

        [SapTarget]
        private void OnTransitionStep()
        {
            CameraPosition = Vector3.LerpUnclamped(Prev.TargetPosition(), Current.TargetPosition(),
                TransitionT);
            CameraRotation = Quaternion.SlerpUnclamped(Prev.TargetRotation(), Current.TargetRotation(), TransitionT);
            CameraProjection = MatrixUtils.Lerp(Prev.TargetProjection(Camera.aspect), Current.TargetProjection(Camera.aspect), TransitionT);
            Current.OnTransitionStep();

            Moved();
        }

        [SapTarget]
        private void OnTransitionComplete()
        {
            TargetManager.RefreshTarget();
            Transitioning = false;
            Current.OnTransitionComplete();
        }

        public void ShowMap(bool show)
        {
            ShowingMap = show;

            ShowMapChanged(show, true);

            Camera.cullingMask = show ? MapMask : WorldMask;
        }

        public void ShowMapTransitionEnded(bool show)
        {
            ShowMapChanged(show, false);
        }

        public void SetTopDownMode(bool topDown)
        {
            _worldData.isTopDownMode = topDown;
            ResetWorldCamera();
        }

        public void ResetWorldCamera()
        {
            if (Current == WorldCamera)
            {
                WorldCamera.LerpToReset();
                OnReset?.Invoke();
            }
        }

        public void UpdateSkyboxAndPostProcessing()
        {
            InteriorEnvironmentDesc.RestoreDefaults();

            var curDimension = Dimensions.CurrentDimension;
            if (curDimension.DimensionType == DimensionType.Overworld)
            {
                _camera.clearFlags = CameraClearFlags.Skybox;
                GamePostProcessingVolume.gameObject.SetActive(true);
            }
            else
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;

                var instance = InteriorInstanceDesc.Get(curDimension.InteriorInstanceId);
                GamePostProcessingVolume.gameObject.SetActive(instance?.DefaultLighting ?? true);

                var environment = InteriorEnvironmentDesc.Get(instance.IntertiorEnvironmentId ?? -1);
                if (environment != null)
                {
                    InteriorEnvironmentDesc.SaveDefaults();
                    if (!string.IsNullOrEmpty(environment.SkyboxMaterial))
                    {
                        _camera.clearFlags = CameraClearFlags.Skybox;
                        AddressableAssetsManager.LoadMaterial(environment.SkyboxMaterial, mat =>
                        {
                            if (mat == null)
                            {
                                Debug.LogError($"Failed to load skybox material '{environment.SkyboxMaterial}'");
                                return;
                            }
                            RenderSettings.skybox = mat;
                        });
                    }
                    RenderSettings.subtractiveShadowColor = environment.RealtimeShadowColor.ToColorARGB();

                    RenderSettings.ambientMode = (AmbientMode)environment.LightingSource;
                    RenderSettings.ambientIntensity = environment.LightingSkyboxIntensity;
                    RenderSettings.ambientSkyColor = environment.LightingGradientSkyColor.ToColorARGB();
                    RenderSettings.ambientEquatorColor = environment.LightingGradientEquatorColor.ToColorARGB();
                    RenderSettings.ambientGroundColor = environment.LightingGradientGroundColor.ToColorARGB();
                    RenderSettings.ambientLight = environment.LightingColorAmbientColor.ToColorARGB();

                    RenderSettings.fog = environment.FogEnable;
                    RenderSettings.fogColor = environment.FogColor.ToColorARGB();
                    RenderSettings.fogMode = (FogMode)environment.FogMode;
                    RenderSettings.fogDensity = environment.FogDensity;
                    RenderSettings.fogStartDistance = environment.FogStartDistance;
                    RenderSettings.fogEndDistance = environment.FogEndDistance;
                }
            }
        }

        public void SetActive(bool active)
        {
            _isActive = active;
        }

        public void SetCullingMaskWorld()
        {
            SetCullingMask(WorldMask);
        }

        public void SetCullingMask(int cullingMask)
        {
            Camera.cullingMask = cullingMask;
        }

        public void ToggleRendering(bool enabled)
        {
            if (enabled)
            {
                Camera.cullingMask = ShowingMap ? MapMask : WorldMask;
                _isActive = true;
                return;
            }

            Camera.cullingMask = 0;
            _isActive = false;
        }
    }
}