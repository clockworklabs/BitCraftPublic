using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;
using BitCraft.Spacetime;

namespace BitCraft
{
    /// <summary>Local visual weather, started automatically in Main by GlobalSnowStartup.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GlobalSnowController : MonoBehaviour
    {
        public static GlobalSnowController Active { get; private set; }

        public enum WinterStage
        {
            [InspectorName("Stage 1: Early snow")] Stage1EarlySnow,
            [InspectorName("Stage 2: Settling snow")] Stage2SettlingSnow,
            [InspectorName("Stage 3: Full winter")] Stage3FullWinter
        }
        [System.Serializable]
        public sealed class WinterPreset
        {
            [Range(0, 1)] public float groundCoverage = 1;
            [Tooltip("World-space patch frequency. Smaller values make larger patches.")]
            [Range(0.01f, 0.3f)] public float patchScale = 0.07f;
            [Range(0, 1)] public float foliageAndBuildingCoverage = 1;
            [Tooltip("Keep resources harvested with the Foraging profession free of snow so their tiers remain readable.")]
            public bool excludeForagingResources = true;
            [Range(0, 0.95f)] public float objectMinimumUpNormal = 0.35f;
            [Tooltip("Bends the patch pattern to break up straight grid-aligned edges.")]
            [Range(0, 1)] public float patchWarp = 0.6f;
            [Tooltip("Adds smaller, rotated variations to patch boundaries.")]
            [Range(0, 1)] public float patchDetail = 0.25f;
            [Header("Snow cover")]
            [Tooltip("Snow opacity. Ground area is controlled separately by the selected winter preset.")]
            [Range(0, 1)] public float coverage = 0.98f;
            public Color snowColor = new Color(223f / 255f, 245f / 255f, 1f);
            [Tooltip("How much colour from the sunlight and ambient light reaches the snow.")]
            [Range(0, 1)] public float lightingSaturation = 0;
            [Tooltip("Minimum light on open snow. Adds a neutral fill at night and dawn/dusk.")]
            [Range(0, 2)] public float minimumSnowBrightness = 0.2f;
            [Tooltip("Overall snow brightness, applied after the minimum-light adjustment.")]
            [Range(0.25f, 2)] public float snowBrightness = 1;
            [Range(0, 0.95f)] public float minimumUpNormal = 0.35f;
            [Range(0.01f, 0.5f)] public float slopeSoftness = 0.2f;
            [Min(1)] public float drawDistance = 700f;
            public bool previewInSceneView = true;
            [Header("Geometry snow (Enhanced)")]
            [Range(0.05f, 1.5f)] public float geometryThickness = 0.35f;
            [Range(8, 512)] public float geometryRadius = 32;
            [Tooltip("Near-field spacing. Larger, coarser chunks cover the distance; paving boundaries refine separately.")]
            [Range(0.75f, 4)] public float geometryCellSize = 1.5f;
            [Range(0, 0.6f)] public float geometryHeightVariation = 0.25f;
            [Tooltip("Distance over which the ground layer slopes down to paving.")]
            [Range(0.2f, 3)] public float geometryPavingFade = 1.2f;

            [Header("Performance")]
            [Tooltip("Reconstruct surface normals with derivatives instead of five depth samples.")]
            public bool fastNormals = false;
            public bool receiveShadows = true;
            [Range(100, 10000)] public int maximumFlakes = 3000;

            [Header("Winter colour grade")]
            [Range(-100, 100)] public float saturation = -2;
            public Color sceneTint = new Color(215f / 255f, 250f / 255f, 1f);
            [Range(0, 1)] public float tintStrength = 0.234f;
            [Header("World shadows")]
            [Tooltip("Actual directional-light shadow strength. Zero removes cast shadows; one gives full shadow opacity.")]
            [Range(0, 1)] public float shadowOpacity = 0.7f;

            [Header("Distance fog")]
            public Color fogColor = new Color(198f / 255f, 241f / 255f, 1f);
            [Min(0)] public float fogStartDistance = 188.8f;
            [Range(0, 0.1f)] public float fogDensity = 0.0056f;
            [Range(0, 1)] public float fogMaxOpacity = 1;
            [Tooltip("How strongly fog brightness follows snow lighting. One matches the night fill; zero keeps fog at its fixed colour.")]
            [Range(0, 1)] public float fogLightingResponse = 1;
            [Range(0, 1)] public float snowfall = 1f;
            [Min(1)] public float radius = 55f;
            [Min(1)] public float height = 100f;
            [Min(0.1f)] public float fallSpeed = 3.5f;
            [Tooltip("Controls cloud density; the filled cloud wraps continuously while moving.")]
            [Min(0)] public float flakesPerSecond = 220f;
            public Vector2 wind = new Vector2(0.7f, 0.25f);
            public Vector2 flakeSize = new Vector2(0.1f, 0.25f);
            public Color flakeColor = new Color(0.9f, 0.95f, 1f, 0.85f);

            [Header("Snow imprints")]
            public bool leaveFootprints = true;
            [Min(0.2f)] public float footprintStepDistance = 2.99f;
            [Min(1)] public float footprintLifetime = 3f;
            [Range(0, 1)] public float footprintStrength = 0.65f;
            public Vector2 footprintSize = new Vector2(0.7f, 1.4f);
            [Min(0)] public float footprintFootSeparation = 0.39f;
            [Tooltip("Allowed difference between a footprint and the rendered ground, including paving offsets.")]
            [Range(0.05f, 1)] public float footprintGroundTolerance = 0.5f;

        }
        [Header("Winter stage")]
        [Tooltip("In the game this is set from winterStage in the client config (StreamingAssets/Config) at startup.")]
        public WinterStage winterStage = WinterStage.Stage3FullWinter;
        public WinterPreset earlySnow = new WinterPreset { groundCoverage = 0.15f, foliageAndBuildingCoverage = 0, objectMinimumUpNormal = 0.9f };
        public WinterPreset settlingSnow = new WinterPreset { groundCoverage = 0.5f, foliageAndBuildingCoverage = 0.2f, objectMinimumUpNormal = 0.8f };
        public WinterPreset fullWinter = new WinterPreset();
        internal WinterPreset SelectedPreset => winterStage == WinterStage.Stage1EarlySnow ? earlySnow
            : winterStage == WinterStage.Stage2SettlingSnow ? settlingSnow : fullWinter;
        internal int StageConfiguration => (int)winterStage ^ SelectedPreset.groundCoverage.GetHashCode() ^ SelectedPreset.patchScale.GetHashCode()
            ^ SelectedPreset.patchWarp.GetHashCode() ^ SelectedPreset.patchDetail.GetHashCode();
        internal float GroundCoverageAt(Vector3 position)
        {
            var origin = Shader.GetGlobalVector("_FloatingOriginOffset");
            return PatchCoverageAt(new Vector2(position.x - origin.x, position.z - origin.z), SelectedPreset);
        }
        internal static float PatchCoverageAt(Vector2 stablePosition, WinterPreset preset)
        {
            if (preset.groundCoverage >= 1) return 1;
            if (preset.groundCoverage <= 0) return 0;
            var p = stablePosition * preset.patchScale;
            var q = new Vector2(0.8f * p.x + 0.6f * p.y, -0.6f * p.x + 0.8f * p.y);
            float Noise(Vector2 v) => GeometrySnowLayer.Mound(v / 0.35f);
            var warp = new Vector2(Noise(q * 0.47f + Vector2.one * 19.1f), Noise(q * 0.47f + Vector2.one * 73.8f)) - Vector2.one * 0.5f;
            q += warp * (2 * preset.patchWarp);
            var detail = new Vector2(0.6f * q.x - 0.8f * q.y, 0.8f * q.x + 0.6f * q.y) * 2.31f + Vector2.one * 12.7f;
            var noise = (Noise(q) + preset.patchDetail * Noise(detail)) / (1 + preset.patchDetail);
            // Value-noise quantile approximation: the area control remains useful at low coverage.
            var threshold = 0.5f + (0.5f - preset.groundCoverage) * 0.7f;
            return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(threshold - 0.035f, threshold + 0.035f, noise));
        }

        [Header("Shared references and weather quality")]
        [Tooltip("Only this game camera receives snow. Defaults to MainCamera.")]
        public Camera worldCamera;

        [Header("Geometry snow (ground layer)")]
        public bool geometrySnow = false;
        public Material geometrySnowMaterial;

        [Header("Falling snow")]
        public Material flakeMaterial;
        [Tooltip("Follow this transform. Defaults to the local player, then the world camera.")]
        public Transform followTarget;
        [Header("Deployable snow tracks")]
        public DeployableSnowTrackSettings deployableFootprints = new DeployableSnowTrackSettings();
        internal SnowDeployableTracks DeployableTracks { get; private set; }
        [Header("Snow-free resources")]
        [Tooltip("Excluded resources whose shaders can't write the snow-free stencil bit are drawn into the exclusion mask within this distance of the camera. Stencil-capable resources are snow-free at any distance.")]
        [Min(0)] public float resourceExclusionDistance = 200f;

        public float coverage => SelectedPreset.coverage;
        public Color snowColor => SelectedPreset.snowColor;
        public float lightingSaturation => SelectedPreset.lightingSaturation;
        public float minimumSnowBrightness => SelectedPreset.minimumSnowBrightness;
        public float snowBrightness => SelectedPreset.snowBrightness;
        public float minimumUpNormal => SelectedPreset.minimumUpNormal;
        public float slopeSoftness => SelectedPreset.slopeSoftness;
        public float drawDistance => SelectedPreset.drawDistance;
        public bool previewInSceneView => SelectedPreset.previewInSceneView;
        public float geometryThickness => SelectedPreset.geometryThickness;
        public float geometryRadius => SelectedPreset.geometryRadius;
        public float geometryCellSize => SelectedPreset.geometryCellSize;
        public float geometryHeightVariation => SelectedPreset.geometryHeightVariation;
        public float geometryPavingFade => SelectedPreset.geometryPavingFade;
        public bool fastNormals => SelectedPreset.fastNormals;
        public bool receiveShadows => SelectedPreset.receiveShadows;
        public int maximumFlakes => SelectedPreset.maximumFlakes;
        public float saturation => SelectedPreset.saturation;
        public Color sceneTint => SelectedPreset.sceneTint;
        public float tintStrength => SelectedPreset.tintStrength;
        public float shadowOpacity => SelectedPreset.shadowOpacity;
        public Color fogColor => SelectedPreset.fogColor;
        public float fogStartDistance => SelectedPreset.fogStartDistance;
        public float fogDensity => SelectedPreset.fogDensity;
        public float fogMaxOpacity => SelectedPreset.fogMaxOpacity;
        public float fogLightingResponse => SelectedPreset.fogLightingResponse;
        public float snowfall => SelectedPreset.snowfall;
        public float radius => SelectedPreset.radius;
        public float height => SelectedPreset.height;
        public float fallSpeed => SelectedPreset.fallSpeed;
        public float flakesPerSecond => SelectedPreset.flakesPerSecond;
        public Vector2 wind => SelectedPreset.wind;
        public Vector2 flakeSize => SelectedPreset.flakeSize;
        public Color flakeColor => SelectedPreset.flakeColor;
        public bool leaveFootprints => SelectedPreset.leaveFootprints;
        public float footprintStepDistance => SelectedPreset.footprintStepDistance;
        public float footprintLifetime => SelectedPreset.footprintLifetime;
        public float footprintStrength => SelectedPreset.footprintStrength;
        public Vector2 footprintSize => SelectedPreset.footprintSize;
        public float footprintFootSeparation => SelectedPreset.footprintFootSeparation;
        public float footprintGroundTolerance => SelectedPreset.footprintGroundTolerance;

        internal SnowFootprintTrail Footprints { get; private set; }
        private GeometrySnowLayer geometryLayer;
        private HexTerrain grassTerrain;
        internal static bool IsExterior => !Application.isPlaying || (Dimensions.CurrentDimensionId == Dimensions.OVERWORLD && !Dimensions.IsChangingDimensions);
        internal static bool WeatherVisible => IsExterior && !MapIsOpen;
        public static bool HidesGrass => Active != null && Active.isActiveAndEnabled && IsExterior && Active.SelectedPreset.groundCoverage >= 1;
        internal static bool MapIsOpen => Application.isPlaying && CameraController.Instance != null && CameraController.Instance.ShowingMap;
        private static readonly int GrassColorId = Shader.PropertyToID("_BitCraftSnowColor");
        private static readonly int GrassParametersId = Shader.PropertyToID("_BitCraftSnowParameters");
        private static readonly int GrassLookId = Shader.PropertyToID("_BitCraftSnowLook");
        private static readonly int SnowAmbientId = Shader.PropertyToID("_BitCraftSnowAmbient");
        private readonly Vector3[] ambientDirections = { Vector3.up };
        private readonly Color[] ambientColors = new Color[1];
        private static readonly int GeometryParametersId = Shader.PropertyToID("_BitCraftSnowGeometry");
        private static readonly int GeometryCenterId = Shader.PropertyToID("_BitCraftSnowCenter");
        private static readonly int GeometryOriginId = Shader.PropertyToID("_BitCraftSnowOrigin");
        private static readonly int StageId = Shader.PropertyToID("_BitCraftSnowStage");
        private static readonly int PatternId = Shader.PropertyToID("_BitCraftSnowPattern");
        private static readonly int SnowEnabledId = Shader.PropertyToID("_BitCraftSnowEnabled");
        private static readonly int TerrainSizeId = Shader.PropertyToID("_BitCraftSnowTerrainSize");
        private const int PavementMaskSize = 512;
        private static readonly int PavementMaskId = Shader.PropertyToID("_BitCraftSnowPavementMask");
        private static readonly int PavementBoundsId = Shader.PropertyToID("_BitCraftSnowPavementBounds");
        private Texture2D pavementMask;
        private Vector2[] pavementPixels;
        private float nextPavementRefresh;
        private float nextPavementCheck;
        private int pavementTileCount = -1;
        private int pavementCenterX, pavementCenterZ;
        private bool pavementHeightsPending;
        private float pavementHeightRetry;
        private float pavementRetryDelay = 1f; // doubled before use, so the first retry is after 2 s as before
        // The mask spans 512 small hexes; re-centre it once the player is a quarter of the way to its edge.
        private const int PavementRecenterDistance = 128;
        private uint pavementDimension;

        private GameObject flakeObject;
        private MeshRenderer flakeRenderer;
        private Mesh flakeMesh;
        private int flakeMeshCount;
        private Vector3 flakePhase;
        private MaterialPropertyBlock flakeProperties;
        private static readonly int FlakePhaseId = Shader.PropertyToID("_SnowFlakePhase");
        private static readonly int FlakeSizeId = Shader.PropertyToID("_SnowFlakeSize");
        private static readonly int FlakeColorId = Shader.PropertyToID("_SnowFlakeColor");
        private static readonly int FlakeCountId = Shader.PropertyToID("_SnowFlakeCount");
        private static readonly int CloudCenterId = Shader.PropertyToID("_SnowCloudCenter");
        private static readonly int CloudSizeId = Shader.PropertyToID("_SnowCloudSize");
        private Volume gradeVolume;
        private VolumeProfile gradeProfile;
        private ColorAdjustments grade;
        private DayNightCycle shadowCycle;
        private Light adjustedShadowLight;
        private float originalShadowStrength;
        private float nextShadowLightSearch;
        private readonly HashSet<Renderer> rendererSet = new HashSet<Renderer>();
        private float nextExclusionRefresh;
        private int previousEntityCount = -1;
        private bool previousForagingExclusion;
        private bool previousAllResourcesExclusion;
        private readonly HashSet<int> pickupResourceIds = new HashSet<int>();
        private readonly HashSet<int> foragingResourceIds = new HashSet<int>();
        private readonly HashSet<int> foragingSkillIds = new HashSet<int>();
        private object foragingConnection;
        private float nextForagingRecipeRefresh;

        public struct ExcludedMesh
        {
            public Renderer renderer;
            public int subMeshStart;
            public int subMeshCount;
        }
        public readonly List<ExcludedMesh> ExcludedMeshes = new List<ExcludedMesh>(128);

        /// <summary>
        /// Stencil bit that keeps the fullscreen snow coat off a surface. Terrain grass and snow-free resources write it
        /// from their own forward pass, so excluding them costs no extra draws. Bit 128 is geometry snow.
        /// </summary>
        public const int SnowFreeStencilBit = 64;

        // Material properties that set the stencil reference of a shader's forward pass.
        private static readonly int FlatKitSnowStencilId = Shader.PropertyToID("_BitCraftSnowStencil");
        private static readonly int GrassSnowStencilId = Shader.PropertyToID("_BitCraftSnowGrassStencil");

        // Snow-free variants are applied a few thousand renderers per refresh, nearest first, so login and fast travel
        // don't hitch while tens of thousands of foraging plants stream in.
        private const int SnowFreeSwapBudget = 2000;

        // One entry per resource entity, kept between refreshes so only new, changed or removed resources do work.
        private sealed class TrackedResource
        {
            public Renderer[] source;
            public Vector3 position;
            public bool excluded;
            public bool marked;
            public int generation;
            public readonly List<Renderer> snowFreeRenderers = new List<Renderer>(4);
            public readonly List<Material[]> originalMaterials = new List<Material[]>(4);
            public readonly List<Material[]> snowFreeMaterials = new List<Material[]>(4);
            public readonly List<ExcludedMesh> fallbackMeshes = new List<ExcludedMesh>(0);
        }

        private readonly Dictionary<ulong, TrackedResource> trackedResources = new Dictionary<ulong, TrackedResource>();
        private readonly List<ulong> removedResourceScratch = new List<ulong>();
        private readonly List<(float distance, TrackedResource resource)> pendingResourceScratch = new List<(float, TrackedResource)>();
        private int resourceGeneration;
        private readonly List<Material> resourceMaterialScratch = new List<Material>();
        private readonly Dictionary<Material, Material> snowFreeVariants = new Dictionary<Material, Material>();
        private readonly Dictionary<Material, Material> snowFreeOriginals = new Dictionary<Material, Material>();

        public Vector3 WeatherCenter => followTarget != null ? followTarget.position
            : Application.isPlaying && Player.Local != null ? Player.Local.transform.position
            : WorldCamera != null ? WorldCamera.transform.position : transform.position;

        public Camera WorldCamera => worldCamera != null ? worldCamera
            : Application.isPlaying && CameraController.Instance != null && CameraController.Instance.Camera != null
                ? CameraController.Instance.Camera : Camera.main;

        private void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning("Only one GlobalSnowController can be active.", this);
                enabled = false;
                return;
            }
            Active = this;
            FloatingOriginManager.OriginShifted += OnOriginShifted;
        }

        private void OnDisable()
        {
            FloatingOriginManager.OriginShifted -= OnOriginShifted;
            ClearResourceExclusions();
            ClearActorExclusions();
            ExcludedMeshes.Clear();
            previousEntityCount = -1;
            nextResourceRefresh = 0;
            ReleaseGrass(grassTerrain);
            grassTerrain = null;
            if (Active == this)
            {
                DisableSnowGlobals();
                Shader.SetGlobalVector(PavementBoundsId, Vector4.zero);
                Active = null;
            }
            if (pavementMask != null) DestroyOwned(pavementMask);
            pavementMask = null;
            pavementPixels = null;
            nextPavementRefresh = 0;
            nextPavementCheck = 0;
            geometryLayer?.Dispose();
            geometryLayer = null;
            RestoreShadowStrength();
            shadowCycle = null;
            nextShadowLightSearch = 0;
            if (flakeObject != null) DestroyOwned(flakeObject);
            if (flakeMesh != null) DestroyOwned(flakeMesh);
            flakeObject = null;
            flakeRenderer = null;
            flakeMesh = null;
            flakeMeshCount = 0;
            if (gradeVolume != null) DestroyOwned(gradeVolume.gameObject);
            if (gradeProfile != null) DestroyOwned(gradeProfile);
            gradeVolume = null;
            gradeProfile = null;
            DestroySnowFreeVariants();
            rendererSet.Clear();
            Footprints?.Dispose();
            Footprints = null;
            DeployableTracks?.Dispose();
            DeployableTracks = null;
        }

        private static void DestroyOwned(Object value)
        {
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void OnOriginShifted(Vector3 delta)
        {
            nextPavementRefresh = 0;
            nextPavementCheck = 0;
            Footprints?.ShiftOrigin(delta);
            DeployableTracks?.ShiftOrigin(delta);
            geometryLayer?.ShiftOrigin(delta);
            // The flake field is world-fixed, so it moves with the world.
            flakePhase += delta;
            foreach (var tracked in trackedResources.Values) tracked.position += delta;
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || Active != this) return;
            var showWinter = WeatherVisible;
            if (gradeVolume != null) gradeVolume.enabled = showWinter;
            if (flakeRenderer != null) flakeRenderer.enabled = showWinter && UserPrefs.FallingSnow;
            geometryLayer?.SetVisible(showWinter && coverage > 0);
            if (!showWinter)
            {
                DisableSnowGlobals();
                if (!IsExterior && grassTerrain != null)
                {
                    ReleaseGrass(grassTerrain);
                    grassTerrain = null;
                }
                else if (grassTerrain != null && grassTerrain.isActiveAndEnabled)
                {
                    // Map open: snow is off, so draw grass with its original materials until it returns.
                    grassTerrain.PlayModeHexTileTerrainBuilder?.SetSnowGrassMaterialsActive(false);
                }
                if (!IsExterior)
                {
                    Footprints?.Clear();
                    DeployableTracks?.Clear();
                }
                RestoreShadowStrength();
                return;
            }
            UpdateSnowSurfaces();
            if (Footprints == null) Footprints = new SnowFootprintTrail();
            Footprints.Update(this);
            if (DeployableTracks == null) DeployableTracks = new SnowDeployableTracks();
            DeployableTracks.Update(this);
            UpdateGrade();
            UpdateShadowStrength();
            RefreshExclusions();
            UpdateFlakes();
        }

        // Falling snow is one static mesh of flake quads. The vertex shader moves the world-fixed flake field by
        // _SnowFlakePhase, wraps it into the cloud box around the player and billboards each quad, so no per-flake
        // CPU work or particle simulation runs each frame.
        private void UpdateFlakes()
        {
            var camera = WorldCamera;
            var target = followTarget != null ? followTarget
                : Player.Local != null ? Player.Local.transform : camera != null ? camera.transform : null;
            if (!UserPrefs.FallingSnow || snowfall <= 0 || flakesPerSecond <= 0 || target == null || flakeMaterial == null)
            {
                if (flakeRenderer != null) flakeRenderer.enabled = false;
                return;
            }

            if (flakeObject == null) CreateFlakes();
            var safeHeight = Mathf.Max(1, height);
            var safeRadius = Mathf.Max(1, radius);
            var limit = Mathf.Clamp(maximumFlakes, 100, 10000);
            if (flakeMeshCount != limit) BuildFlakeMesh(limit);
            var desiredCount = Mathf.Clamp(Mathf.RoundToInt(flakesPerSecond * snowfall * safeHeight / Mathf.Max(0.1f, fallSpeed)), 0, limit);

            var position = target.position + Vector3.up * (safeHeight * 0.2f);
            var size = new Vector3(safeRadius * 2, safeHeight, safeRadius * 2);
            flakeObject.transform.SetPositionAndRotation(position, Quaternion.identity);
            flakePhase += new Vector3(wind.x, -Mathf.Max(0.1f, fallSpeed), wind.y) * Time.deltaTime;
            // Keep the phase small so the wrap in the shader stays precise.
            flakePhase = new Vector3(Mathf.Repeat(flakePhase.x, size.x), Mathf.Repeat(flakePhase.y, size.y), Mathf.Repeat(flakePhase.z, size.z));

            flakeRenderer.sharedMaterial = flakeMaterial;
            flakeRenderer.localBounds = new Bounds(Vector3.zero, size + Vector3.one * 2);
            flakeProperties.SetVector(CloudCenterId, position);
            flakeProperties.SetVector(CloudSizeId, new Vector4(safeRadius, safeHeight * 0.5f, safeRadius, 0));
            flakeProperties.SetVector(FlakePhaseId, flakePhase);
            flakeProperties.SetVector(FlakeSizeId, new Vector4(Mathf.Max(0.01f, flakeSize.x), Mathf.Max(flakeSize.x, flakeSize.y), 0, 0));
            // As a vector, not a colour: particle vertex colours reached the shader without gamma conversion.
            flakeProperties.SetVector(FlakeColorId, flakeColor);
            flakeProperties.SetFloat(FlakeCountId, desiredCount);
            flakeRenderer.SetPropertyBlock(flakeProperties);
            flakeRenderer.enabled = desiredCount > 0;
        }

        private void CreateFlakes()
        {
            flakeObject = new GameObject("Falling Snow (runtime)") { hideFlags = HideFlags.DontSave };
            flakeObject.transform.SetParent(transform, false);
            flakeObject.AddComponent<MeshFilter>();
            flakeRenderer = flakeObject.AddComponent<MeshRenderer>();
            flakeRenderer.shadowCastingMode = ShadowCastingMode.Off;
            flakeRenderer.receiveShadows = false;
            flakeRenderer.lightProbeUsage = LightProbeUsage.Off;
            flakeRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            flakeRenderer.sharedMaterial = flakeMaterial;
            flakeProperties = new MaterialPropertyBlock();
            flakeMeshCount = 0;
        }

        // Each flake is four vertices sharing a unit field position (POSITION), a corner (TEXCOORD0) and its size
        // variation and index (TEXCOORD1). Flakes past _SnowFlakeCount collapse to nothing in the shader.
        private void BuildFlakeMesh(int count)
        {
            // The previous upload made the mesh non-readable, so a new flake count needs a new mesh.
            if (flakeMesh != null && !flakeMesh.isReadable)
            {
                DestroyOwned(flakeMesh);
                flakeMesh = null;
            }

            if (flakeMesh == null)
            {
                flakeMesh = new Mesh { name = "Falling Snow", hideFlags = HideFlags.DontSave };
                flakeObject.GetComponent<MeshFilter>().sharedMesh = flakeMesh;
            }

            var vertices = new Vector3[count * 4];
            var corners = new Vector2[count * 4];
            var flakeData = new Vector2[count * 4];
            var indices = new int[count * 6];
            var random = new System.Random(1234);
            for (var i = 0; i < count; i++)
            {
                var field = new Vector3((float)random.NextDouble(), (float)random.NextDouble(), (float)random.NextDouble());
                // Stable per-flake size variation, as before.
                var data = new Vector2(Mathf.Repeat(i * 0.618034f, 1), i);
                for (var c = 0; c < 4; c++)
                {
                    vertices[i * 4 + c] = field;
                    flakeData[i * 4 + c] = data;
                }

                corners[i * 4] = new Vector2(0, 0);
                corners[i * 4 + 1] = new Vector2(1, 0);
                corners[i * 4 + 2] = new Vector2(1, 1);
                corners[i * 4 + 3] = new Vector2(0, 1);
                indices[i * 6] = i * 4;
                indices[i * 6 + 1] = i * 4 + 1;
                indices[i * 6 + 2] = i * 4 + 2;
                indices[i * 6 + 3] = i * 4;
                indices[i * 6 + 4] = i * 4 + 2;
                indices[i * 6 + 5] = i * 4 + 3;
            }

            flakeMesh.Clear();
            flakeMesh.indexFormat = count * 4 > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            flakeMesh.vertices = vertices;
            flakeMesh.uv = corners;
            flakeMesh.uv2 = flakeData;
            flakeMesh.SetTriangles(indices, 0, false);
            flakeMesh.UploadMeshData(true);
            flakeMeshCount = count;
        }

        private void UpdateGrade()
        {
            if (gradeVolume == null)
            {
                var child = new GameObject("Winter Colour Grade (runtime)") { hideFlags = HideFlags.DontSave };
                child.transform.SetParent(transform, false);
                // The project's world camera volume mask includes Default (bit 0).
                child.layer = 0;
                gradeVolume = child.AddComponent<Volume>();
                gradeVolume.isGlobal = true;
                gradeVolume.priority = 1000;
                gradeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                gradeProfile.hideFlags = HideFlags.DontSave;
                grade = gradeProfile.Add<ColorAdjustments>();
                gradeVolume.sharedProfile = gradeProfile;
            }
            // Use URP's existing colour LUT: no additional full-screen colour-buffer copy.
            grade.saturation.Override(saturation);
            grade.colorFilter.Override(Color.Lerp(Color.white, sceneTint, tintStrength));
        }

        internal void UpdateSnowSurfaceGlobals()
        {
            if (!WeatherVisible)
            {
                DisableSnowGlobals();
                return;
            }
            var preset = SelectedPreset;
            Shader.SetGlobalFloat(SnowEnabledId, 1);
            Shader.SetGlobalVector(StageId, new Vector4(preset.groundCoverage, preset.patchScale, preset.foliageAndBuildingCoverage, preset.objectMinimumUpNormal));
            Shader.SetGlobalVector(PatternId, new Vector4(preset.patchWarp, preset.patchDetail, 0, 0));
            var heightMap = Shader.GetGlobalTexture("_HexTerrainHeightMap");
            Shader.SetGlobalVector(TerrainSizeId, heightMap != null
                ? new Vector4(1f / heightMap.width, 1f / heightMap.height, heightMap.width, heightMap.height) : Vector4.zero);
            Shader.SetGlobalColor(GrassColorId, snowColor);
            Shader.SetGlobalVector(GrassParametersId, new Vector4(coverage, minimumSnowBrightness, snowBrightness, 0));
            Shader.SetGlobalVector(GrassLookId, new Vector4(lightingSaturation, receiveShadows ? 1 : 0, 0, 0));
            Shader.SetGlobalVector(GeometryParametersId, new Vector4(geometryThickness, geometryRadius, geometryHeightVariation, geometrySnow ? 1 : 0));
            Shader.SetGlobalVector(GeometryCenterId, WeatherCenter);
            Shader.SetGlobalVector(GeometryOriginId, Shader.GetGlobalVector("_FloatingOriginOffset"));
            // Both the material and fullscreen pass use this same environment sample.
            RenderSettings.ambientProbe.Evaluate(ambientDirections, ambientColors);
            var ambient = ambientColors[0];
            Shader.SetGlobalVector(SnowAmbientId, new Vector4(Mathf.Max(0, ambient.r), Mathf.Max(0, ambient.g), Mathf.Max(0, ambient.b), 0));
        }

        private static void DisableSnowGlobals()
        {
            Shader.SetGlobalFloat(SnowEnabledId, 0);
            Shader.SetGlobalVector(GrassParametersId, Vector4.zero);
            Shader.SetGlobalVector(GeometryParametersId, Vector4.zero);
        }

        private void UpdateSnowSurfaces()
        {
            UpdateSnowSurfaceGlobals();
            UpdatePavementMask();
            var scene = MainSceneController.Shared;
            var terrain = scene != null ? scene.HexTerrain : null;
            if (grassTerrain != terrain)
            {
                ReleaseGrass(grassTerrain);
                grassTerrain = terrain;
            }
            var builder = grassTerrain != null ? grassTerrain.PlayModeHexTileTerrainBuilder : null;
            if (builder != null)
            {
                builder.SetSnowGrassHidden(HidesGrass);
                builder.SetSnowGrassMaterialsActive(true);
            }
            if (geometrySnow && geometrySnowMaterial != null && Player.Local != null && terrain != null)
            {
                if (geometryLayer == null) geometryLayer = new GeometrySnowLayer();
                geometryLayer.Update(this);
            }
            else if (geometryLayer != null)
            {
                geometryLayer.Dispose();
                geometryLayer = null;
            }
        }

        private static void ReleaseGrass(HexTerrain terrain)
        {
            if (terrain == null || !terrain.isActiveAndEnabled) return;
            var builder = terrain.PlayModeHexTileTerrainBuilder;
            if (builder == null) return;
            builder.SetSnowGrassHidden(false);
            builder.SetSnowGrassMaterialsActive(false);
        }

        private void UpdatePavementMask()
        {
            if (SpacetimeService.conn == null || Player.Local == null)
            {
                Shader.SetGlobalVector(PavementBoundsId, Vector4.zero);
                return;
            }
            // Paving rarely changes, so the mask is rebuilt (and re-uploaded) only when paving is added or removed, the
            // player moves far enough to re-centre it, the dimension changes, terrain under paving finishes loading,
            // or as a slow fallback. With no paving at all, no mask is kept.
            var now = Time.unscaledTime;
            if (now < nextPavementCheck) return;
            nextPavementCheck = now + 0.5f;
            var dimension = Dimensions.CurrentDimensionId;
            var paving = SpacetimeService.conn.Db.PavedTileState;
            var pavingCount = paving.Count;
            var center = SmallHexTile.FromPosition(WeatherCenter, dimension).Coordinates.ToOffsetCoordinates();
            var moved = Mathf.Max(Mathf.Abs(center.X - pavementCenterX), Mathf.Abs(center.Z - pavementCenterZ));
            if ((pavementMask != null || pavingCount == 0) && dimension == pavementDimension && pavingCount == pavementTileCount && moved < PavementRecenterDistance
                && now < nextPavementRefresh && !(pavementHeightsPending && now >= pavementHeightRetry)) return;
            pavementDimension = dimension;
            pavementTileCount = pavingCount;
            pavementCenterX = center.X;
            pavementCenterZ = center.Z;
            nextPavementRefresh = now + 30f;
            pavementHeightsPending = false;
            if (pavingCount == 0)
            {
                Shader.SetGlobalVector(PavementBoundsId, Vector4.zero);
                return;
            }
            if (pavementMask == null)
            {
                // One point-sampled texel per small hex, independent of paving material/prefab.
                // Height prevents a paved courtyard from also excluding the roof above it.
                pavementMask = new Texture2D(PavementMaskSize, PavementMaskSize, TextureFormat.RGFloat, false, true)
                {
                    name = "Snow pavement exclusion",
                    hideFlags = HideFlags.DontSave,
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                pavementPixels = new Vector2[PavementMaskSize * PavementMaskSize];
            }
            System.Array.Clear(pavementPixels, 0, pavementPixels.Length);
            var minX = center.X - PavementMaskSize / 2;
            var minZ = center.Z - PavementMaskSize / 2;
            foreach (var tile in paving.Iter())
            {
                var location = LocationState.Get(tile.EntityId);
                if (location == null || location.Dimension != dimension) continue;
                var x = location.X - minX;
                var z = location.Z - minZ;
                if (x < 0 || z < 0 || x >= PavementMaskSize || z >= PavementMaskSize) continue;
                var position = location.SmallHexTileCoordinates.ToCenterPosition();
                var height = HexTerrainUtil.GetPlayerSurfaceElevation(new Vector2(position.x, position.z));
                if (float.IsNaN(height) || float.IsInfinity(height))
                {
                    // Terrain not loaded yet: try again shortly rather than waiting for the slow fallback.
                    pavementHeightsPending = true;
                    continue;
                }
                pavementPixels[z * PavementMaskSize + x] = new Vector2(1, height);
            }
            // Retry soon after terrain under paving was missing, backing off while it stays unloaded so a distant
            // paved tile can't force a full rebuild every few seconds.
            pavementRetryDelay = pavementHeightsPending ? Mathf.Min(pavementRetryDelay * 2, 30f) : 1f;
            pavementHeightRetry = now + pavementRetryDelay;
            pavementMask.SetPixelData(pavementPixels, 0);
            pavementMask.Apply(false, false);
            Shader.SetGlobalTexture(PavementMaskId, pavementMask);
            Shader.SetGlobalVector(PavementBoundsId, new Vector4(minX, minZ, 1f / PavementMaskSize, PavementMaskSize));
        }

        internal float GeometrySurfaceLift(Vector3 position)
        {
            if (!geometrySnow || geometryLayer == null) return 0;
            return geometryLayer.SurfaceLift(position, this);
        }

        private void UpdateShadowStrength()
        {
            // Main has no RenderSettings.sun assignment. Use the actual day/night light,
            // resolving its owner only at startup or when a scene replaces it.
            if (shadowCycle == null && Time.unscaledTime >= nextShadowLightSearch)
            {
                shadowCycle = FindObjectOfType<DayNightCycle>();
                nextShadowLightSearch = Time.unscaledTime + 1;
            }
            var light = shadowCycle != null ? shadowCycle.Sun : RenderSettings.sun;
            if (light != adjustedShadowLight)
            {
                RestoreShadowStrength();
                adjustedShadowLight = light;
                if (light != null) originalShadowStrength = light.shadowStrength;
            }
            if (adjustedShadowLight != null) adjustedShadowLight.shadowStrength = Mathf.Clamp01(shadowOpacity);
        }

        private void RestoreShadowStrength()
        {
            if (adjustedShadowLight != null) adjustedShadowLight.shadowStrength = originalShadowStrength;
            adjustedShadowLight = null;
        }

        private void RefreshExclusions()
        {
            var manager = MainSceneController.Shared != null ? MainSceneController.Shared.VisibleEntityManager : null;
            var excludeForaging = SelectedPreset.excludeForagingResources;
            var excludeAllResources = !UserPrefs.SnowOnResources;
            var now = Time.unscaledTime;

            // Actors move and spawn near the player, so a change in their count refreshes them at once. Resources only
            // matter within the exclusion distance and are refreshed on a timer, or at once when the settings change.
            var actorCount = PetEntity.AllPets.Count + (manager != null ? manager.Players.Count + manager.Enemies.Count
                + manager.Npcs.Count + manager.Deployables.Count : 0);
            var refreshActors = actorCount != previousEntityCount || now >= nextExclusionRefresh;
            var settingsChanged = excludeForaging != previousForagingExclusion || excludeAllResources != previousAllResourcesExclusion;
            var refreshResources = settingsChanged || now >= nextResourceRefresh;
            if (!refreshActors && !refreshResources) return;

            if (refreshActors)
            {
                previousEntityCount = actorCount;
                nextExclusionRefresh = now + 0.5f;
                RefreshActorExclusions(manager, now);
            }

            if (refreshResources)
            {
                previousForagingExclusion = excludeForaging;
                previousAllResourcesExclusion = excludeAllResources;
                nextResourceRefresh = now + 0.5f;
                if (manager != null && SpacetimeService.conn != null) RefreshResourceExclusions(manager, excludeForaging, excludeAllResources);
                else ClearResourceExclusions();
            }

            ExcludedMeshes.Clear();
            ExcludedMeshes.AddRange(actorFallbackMeshes);
            ExcludedMeshes.AddRange(resourceFallbackMeshes);
        }

        #region Actor exclusions

        /// <summary>
        /// Rendering layer bit on actor renderers (players, enemies, NPCs, deployables, pets). They are drawn into the
        /// snow exclusion mask by one DrawRenderers call with the mask material as an override.
        /// </summary>
        public const uint ActorExclusionRenderingLayer = 1u << 29;

        /// <summary>Number of actor renderers currently carrying <see cref="ActorExclusionRenderingLayer"/>.</summary>
        public int ExcludedActorRendererCount => markedActorRenderers.Count;

        // Equipment and cosmetics are spawned after an actor initialises, so its children are rescanned periodically
        // instead of on every refresh.
        private const float ActorRescanInterval = 2f;

        private sealed class TrackedActor
        {
            public readonly List<Renderer> renderers = new List<Renderer>(16);
            public float nextScan;
            public int generation;
        }

        private float nextResourceRefresh;
        private int actorGeneration;
        private readonly Dictionary<Component, TrackedActor> trackedActors = new Dictionary<Component, TrackedActor>();
        private readonly List<Component> removedActorScratch = new List<Component>();
        private readonly HashSet<Renderer> markedActorRenderers = new HashSet<Renderer>();
        private readonly HashSet<Renderer> actorRendererScratch = new HashSet<Renderer>();
        private readonly List<Renderer> unmarkScratch = new List<Renderer>();
        private readonly List<ExcludedMesh> actorFallbackMeshes = new List<ExcludedMesh>();
        private readonly List<ExcludedMesh> resourceFallbackMeshes = new List<ExcludedMesh>();
        private readonly Dictionary<Shader, bool> forwardPassSupport = new Dictionary<Shader, bool>();
        // ShaderTagId can't be created while Unity constructs the MonoBehaviour, so the tags live in a nested class that
        // initialises on first use.
        private static class PassTags
        {
            public static readonly ShaderTagId LightMode = new ShaderTagId("LightMode");
            public static readonly ShaderTagId UniversalForward = new ShaderTagId("UniversalForward");
            public static readonly ShaderTagId UniversalForwardOnly = new ShaderTagId("UniversalForwardOnly");
            // URP draws untagged passes (for example the character cel Shader Graph) as SRPDefaultUnlit.
            public static readonly ShaderTagId SRPDefaultUnlit = new ShaderTagId("SRPDefaultUnlit");
        }

        private void RefreshActorExclusions(VisibleEntityManager manager, float now)
        {
            var generation = ++actorGeneration;
            actorRendererScratch.Clear();
            actorFallbackMeshes.Clear();
            rendererSet.Clear();
            if (manager != null)
            {
                foreach (var entity in manager.Players.Values) TrackActor(entity, generation, now);
                foreach (var entity in manager.Enemies.Values) TrackActor(entity, generation, now);
                foreach (var entity in manager.Npcs.Values) TrackActor(entity, generation, now);
                foreach (var entity in manager.Deployables.Values) TrackActor(entity, generation, now);
            }
            TrackActor(Player.Local, generation, now);
            foreach (var pet in PetEntity.AllPets.Values) TrackActor(pet, generation, now);

            removedActorScratch.Clear();
            foreach (var pair in trackedActors)
                if (pair.Value.generation != generation) removedActorScratch.Add(pair.Key);
            foreach (var actor in removedActorScratch) trackedActors.Remove(actor);

            // Unmark renderers that left (actors are pooled), then mark or re-mark the current set. Re-marking also
            // restores the bit if OutlineManager restored a mask captured before it was set.
            unmarkScratch.Clear();
            foreach (var renderer in markedActorRenderers)
                if (!actorRendererScratch.Contains(renderer)) unmarkScratch.Add(renderer);
            foreach (var renderer in unmarkScratch)
            {
                markedActorRenderers.Remove(renderer);
                if (renderer != null) renderer.renderingLayerMask &= ~ActorExclusionRenderingLayer;
            }

            foreach (var renderer in actorRendererScratch)
            {
                markedActorRenderers.Add(renderer);
                if ((renderer.renderingLayerMask & ActorExclusionRenderingLayer) == 0)
                    renderer.renderingLayerMask |= ActorExclusionRenderingLayer;
            }
        }

        private void TrackActor(Component actor, int generation, float now)
        {
            if (actor == null) return;
            if (!trackedActors.TryGetValue(actor, out var tracked))
            {
                tracked = new TrackedActor();
                trackedActors.Add(actor, tracked);
            }

            if (tracked.generation == generation) return;
            tracked.generation = generation;
            if (now >= tracked.nextScan)
            {
                tracked.renderers.Clear();
                actor.GetComponentsInChildren(true, tracked.renderers);
                // Spread rescans so actors spawned together don't all rescan on the same frame.
                tracked.nextScan = now + ActorRescanInterval * Random.Range(0.75f, 1.25f);
            }

            foreach (var renderer in tracked.renderers) CollectActorRenderer(renderer);
        }

        private void CollectActorRenderer(Renderer renderer)
        {
            if (renderer == null || !rendererSet.Add(renderer)) return;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
            if (mesh == null) return;
            if (HasForwardPass(renderer)) actorRendererScratch.Add(renderer);
            else actorFallbackMeshes.Add(new ExcludedMesh { renderer = renderer, subMeshCount = mesh.subMeshCount });
        }

        // DrawRenderers selects renderers by their own materials' LightMode tags, then draws the override material.
        private bool HasForwardPass(Renderer renderer)
        {
            renderer.GetSharedMaterials(resourceMaterialScratch);
            if (resourceMaterialScratch.Count == 0) return false;
            foreach (var material in resourceMaterialScratch)
            {
                if (material == null || material.shader == null) return false;
                var shader = material.shader;
                if (!forwardPassSupport.TryGetValue(shader, out var supported))
                {
                    supported = false;
                    for (var pass = 0; pass < shader.passCount && !supported; pass++)
                    {
                        var lightMode = shader.FindPassTagValue(pass, PassTags.LightMode);
                        supported = lightMode == PassTags.UniversalForward || lightMode == PassTags.UniversalForwardOnly
                            || lightMode == PassTags.SRPDefaultUnlit || lightMode == ShaderTagId.none;
                    }
                    forwardPassSupport.Add(shader, supported);
                }
                if (!supported) return false;
            }
            return true;
        }

        private void ClearActorExclusions()
        {
            foreach (var renderer in markedActorRenderers)
                if (renderer != null) renderer.renderingLayerMask &= ~ActorExclusionRenderingLayer;
            markedActorRenderers.Clear();
            trackedActors.Clear();
            actorFallbackMeshes.Clear();
        }

        #endregion

        private bool trackedExcludeForaging;
        private bool trackedExcludeAllResources;
        private int trackedResourceIdSignature = -1;

        // Updates resource exclusions incrementally: only resources that are new, whose model changed or that despawned
        // do work. Renderers whose shaders have a snow stencil property get snow-free material variants and need no
        // extra draws; the rest fall back to per-mesh mask draws within resourceExclusionDistance.
        private void RefreshResourceExclusions(VisibleEntityManager manager, bool excludeForaging, bool excludeAllResources)
        {
            if (!excludeAllResources) RefreshResourceExclusionIds();
            var idSignature = excludeAllResources ? 0 : pickupResourceIds.Count * 7919 + foragingResourceIds.Count;
            if (excludeForaging != trackedExcludeForaging || excludeAllResources != trackedExcludeAllResources
                || idSignature != trackedResourceIdSignature)
            {
                ClearResourceExclusions();
                trackedExcludeForaging = excludeForaging;
                trackedExcludeAllResources = excludeAllResources;
                trackedResourceIdSignature = idSignature;
            }

            var camera = WorldCamera;
            var cameraPosition = camera != null ? camera.transform.position : WeatherCenter;
            var fallbackDistance = Mathf.Min(resourceExclusionDistance, Mathf.Max(1, drawDistance));
            var fallbackDistanceSqr = fallbackDistance * fallbackDistance;
            var generation = ++resourceGeneration;
            resourceFallbackMeshes.Clear();
            pendingResourceScratch.Clear();

            // Restore despawned resources first. Their models are pooled and may already belong to a new resource,
            // which must see (and record) the original materials, not the snow-free copies.
            removedResourceScratch.Clear();
            foreach (var pair in trackedResources)
                if (!manager.ResourcesByEntityId.ContainsKey(pair.Key)) removedResourceScratch.Add(pair.Key);
            foreach (var entityId in removedResourceScratch)
            {
                SetSnowFree(trackedResources[entityId], false);
                trackedResources.Remove(entityId);
            }

            foreach (var pair in manager.ResourcesByEntityId)
            {
                var feature = pair.Value;
                // Use already loaded renderers rather than forcing models to spawn.
                var renderers = feature?.GetRenderers();
                if (!trackedResources.TryGetValue(pair.Key, out var tracked))
                {
                    if (renderers == null) continue;
                    tracked = new TrackedResource();
                    trackedResources.Add(pair.Key, tracked);
                }

                tracked.generation = generation;
                if (!ReferenceEquals(renderers, tracked.source))
                {
                    // New resource, a respawned model or the renderer list refreshed after Start().
                    SetSnowFree(tracked, false);
                    tracked.source = renderers;
                    tracked.excluded = renderers != null && IsExcludedResource(pair.Key, excludeForaging, excludeAllResources);
                    CollectResourceRenderers(tracked);
                    // Resources don't move; floating origin shifts are applied in OnOriginShifted.
                    if (tracked.excluded) tracked.position = feature.GetRootPosition();
                }

                if (!tracked.excluded) continue;

                var distanceSqr = (tracked.position - cameraPosition).sqrMagnitude;
                if (!tracked.marked && tracked.snowFreeRenderers.Count > 0) pendingResourceScratch.Add((distanceSqr, tracked));
                if (tracked.fallbackMeshes.Count > 0 && distanceSqr <= fallbackDistanceSqr)
                    resourceFallbackMeshes.AddRange(tracked.fallbackMeshes);
            }

            // Nearest first, within the swap budget; the rest follow on later refreshes.
            pendingResourceScratch.Sort((a, b) => a.distance.CompareTo(b.distance));
            var budget = SnowFreeSwapBudget;
            foreach (var (_, tracked) in pendingResourceScratch)
            {
                if (budget <= 0) break;
                SetSnowFree(tracked, true);
                budget -= tracked.snowFreeRenderers.Count;
            }
        }

        private bool IsExcludedResource(ulong entityId, bool excludeForaging, bool excludeAllResources)
        {
            if (excludeAllResources) return true;
            var state = ResourceState.Get(entityId);
            return state != null && (pickupResourceIds.Contains(state.ResourceId)
                || (excludeForaging && foragingResourceIds.Contains(state.ResourceId)));
        }

        private void CollectResourceRenderers(TrackedResource tracked)
        {
            tracked.snowFreeRenderers.Clear();
            tracked.originalMaterials.Clear();
            tracked.snowFreeMaterials.Clear();
            tracked.fallbackMeshes.Clear();
            if (!tracked.excluded || tracked.source == null) return;
            foreach (var renderer in tracked.source) CollectResourceRenderer(tracked, renderer);
        }

        private void CollectResourceRenderer(TrackedResource tracked, Renderer renderer)
        {
            if (renderer == null) return;
            Mesh mesh = null;
            if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
            else if (renderer is MeshRenderer && renderer.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
            if (mesh == null) return;
            renderer.GetSharedMaterials(resourceMaterialScratch);
            var allSupported = resourceMaterialScratch.Count > 0;
            foreach (var material in resourceMaterialScratch)
                allSupported &= GetSnowFreeVariant(material) != null;
            if (!allSupported)
            {
                tracked.fallbackMeshes.Add(new ExcludedMesh { renderer = renderer, subMeshStart = 0, subMeshCount = mesh.subMeshCount });
                return;
            }

            var originals = resourceMaterialScratch.ToArray();
            // A pooled renderer can still wear snow-free copies; record the real materials so restoring never
            // assigns a copy that is later destroyed.
            for (var i = 0; i < originals.Length; i++)
                if (originals[i] != null && snowFreeOriginals.TryGetValue(originals[i], out var source)) originals[i] = source;
            var variants = new Material[originals.Length];
            for (var i = 0; i < originals.Length; i++) variants[i] = GetSnowFreeVariant(originals[i]);
            tracked.snowFreeRenderers.Add(renderer);
            tracked.originalMaterials.Add(originals);
            tracked.snowFreeMaterials.Add(variants);
        }

        // A copy of the material whose forward pass writes the snow-free stencil bit. One variant per source material,
        // shared by every excluded renderer, so batching between them is unchanged.
        private Material GetSnowFreeVariant(Material material)
        {
            if (material == null) return null;
            if (snowFreeOriginals.ContainsKey(material)) return material;
            if (snowFreeVariants.TryGetValue(material, out var variant)) return variant;
            var stencilId = material.HasProperty(FlatKitSnowStencilId) ? FlatKitSnowStencilId
                : material.HasProperty(GrassSnowStencilId) ? GrassSnowStencilId : 0;
            if (stencilId != 0)
            {
                variant = new Material(material) { name = material.name + " (snow free)", hideFlags = HideFlags.DontSave };
                variant.SetFloat(stencilId, SnowFreeStencilBit);
                snowFreeOriginals.Add(variant, material);
            }
            snowFreeVariants.Add(material, variant);
            return variant;
        }

        private void SetSnowFree(TrackedResource tracked, bool snowFree)
        {
            if (tracked.marked == snowFree) return;
            tracked.marked = snowFree;
            for (var i = 0; i < tracked.snowFreeRenderers.Count; i++)
            {
                var renderer = tracked.snowFreeRenderers[i];
                if (renderer == null) continue;
                // A pooled model may have moved on to another resource; only restore renderers still wearing ours.
                if (!snowFree && renderer.sharedMaterial != tracked.snowFreeMaterials[i][0]) continue;
                renderer.sharedMaterials = snowFree ? tracked.snowFreeMaterials[i] : tracked.originalMaterials[i];
            }
        }

        private void ClearResourceExclusions()
        {
            foreach (var tracked in trackedResources.Values) SetSnowFree(tracked, false);
            trackedResources.Clear();
            resourceFallbackMeshes.Clear();
            trackedResourceIdSignature = -1;
        }

        private void DestroySnowFreeVariants()
        {
            foreach (var variant in snowFreeVariants.Values)
                if (variant != null) DestroyOwned(variant);
            snowFreeVariants.Clear();
            snowFreeOriginals.Clear();
        }

        private void RefreshResourceExclusionIds()
        {
            if (ReferenceEquals(foragingConnection, SpacetimeService.conn) && Time.unscaledTime < nextForagingRecipeRefresh) return;
            foragingConnection = SpacetimeService.conn;
            nextForagingRecipeRefresh = Time.unscaledTime + 5;
            foragingResourceIds.Clear();
            foragingSkillIds.Clear();
            pickupResourceIds.Clear();
            // Asset identities are independent of translated resource names and profession recipes.
            foreach (var resource in ResourceDesc.Enumerator)
                if (resource.ModelAssetName == "Resources/Sticks" || resource.ModelAssetName == "Resources/FlintBoulder")
                    pickupResourceIds.Add(resource.Id);
            foreach (var skill in SkillDesc.Enumerator)
                if (skill.SkillType == (int)SkillType.Foraging) foragingSkillIds.Add(skill.Id);
            foreach (var recipe in ExtractionRecipeDesc.Enumerator)
            {
                if (recipe.ResourceId == 0) continue;
                if (recipe.LevelRequirements != null)
                    foreach (var requirement in recipe.LevelRequirements)
                        if (foragingSkillIds.Contains(requirement.SkillId)) foragingResourceIds.Add(recipe.ResourceId);
                if (recipe.ExperiencePerProgress != null)
                    foreach (var experience in recipe.ExperiencePerProgress)
                        if (foragingSkillIds.Contains(experience.SkillId)) foragingResourceIds.Add(recipe.ResourceId);
            }
        }

    }
}