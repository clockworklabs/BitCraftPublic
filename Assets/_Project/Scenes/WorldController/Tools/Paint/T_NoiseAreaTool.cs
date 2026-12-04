using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using Sirenix.OdinInspector;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BitCraft
{
    public class T_NoiseAreaTool : T_PointTool
    {
        public static T_NoiseAreaTool Instance;
        private static readonly int FillOpacity = Shader.PropertyToID("_FillOpacity");

        public enum DistributionMode { Noise, Coverage }
        public enum AnimationPlaybackMode { Tower, Chunk }

        public static event Action<DistributionMode, DistributionMode> OnDistributionModeChanged;
        public static event Action OnCoverageRegenerated;

        [Header("Distribution")]
        [SerializeField] private DistributionMode _distribution = DistributionMode.Noise;

        public DistributionMode Distribution
        {
            get => _distribution;
            set
            {
                if (_distribution == value) return;
                var prev = _distribution;
                _distribution = value;
                OnDistributionModeChanged?.Invoke(prev, value);
            }
        }

        [Header("Coverage Settings")]
        [Tooltip("Optional: Reference a CoverageSettingsAsset for shared/preset settings. If null, uses inline settings below.")]
        public CoverageSettingsAsset CoverageSettingsAsset;

        [Tooltip("When enabled, automatically syncs from SO asset changes and regenerates. Edit the SO to update.")]
        [ShowIf("@CoverageSettingsAsset != null")]
        public bool SyncFromAsset = true;

        [Tooltip("Inline coverage settings (used when CoverageSettingsAsset is null or SyncFromAsset is off).")]
        [HideIf("@CoverageSettingsAsset != null && SyncFromAsset")]
        public CoverageSettings CoverageSettingsAssetInstance = new();

        /// <summary>
        /// Gets the active coverage settings (from asset if assigned and syncing, otherwise inline).
        /// </summary>
        public CoverageSettings ActiveCoverageSettings =>
            (CoverageSettingsAsset != null && SyncFromAsset) ? CoverageSettingsAsset.Settings : CoverageSettingsAssetInstance;

#if UNITY_EDITOR
        [HorizontalGroup("CoverageAssetButtons")]
        [Button("Load From Asset"), ShowIf("@CoverageSettingsAsset != null && !SyncFromAsset")]
        private void LoadSettingsFromAsset()
        {
            if (CoverageSettingsAsset == null) return;
            CoverageSettingsAssetInstance = CoverageSettingsAsset.Settings.Clone();
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[T_NoiseAreaTool] Loaded settings from asset: {CoverageSettingsAsset.name}");
        }
        
        [HorizontalGroup("CoverageAssetButtons")]
        [Button("Save To Asset"), ShowIf("@CoverageSettingsAsset != null && !SyncFromAsset")]
        private void SaveSettingsToAsset()
        {
            if (CoverageSettingsAsset == null) return;
            CoverageSettingsAsset.Settings = CoverageSettingsAssetInstance.Clone();
            UnityEditor.EditorUtility.SetDirty(CoverageSettingsAsset);
            UnityEditor.AssetDatabase.SaveAssets();
            Debug.Log($"[T_NoiseAreaTool] Saved settings to asset: {CoverageSettingsAsset.name}");
        }
        
#endif

        [Tooltip("Show existing buildings as orange diamond points on the map. Useful for seeing where MinDistanceFromBuildings constraint applies.")]
        public bool ShowBuildings = false;

        [Tooltip("Show existing player claims as cyan diamond points on the map. Shows MinDistanceFromClaims exclusion radius when set.")]
        public bool ShowClaims = false;

        [Tooltip("Automatically regenerate when settings change. Disable for manual control via Generate button.")]
        public bool AutoUpdateOnSettingsChange = false;

        [Header("Scene / World")] public Camera Cam;
        public float PlaneY = 0f;
        public float UnitsPerKm = 1000f;

        public enum ShapeTypeCode { Rectangle, Ellipse }

        [Header("Shape")] public ShapeTypeCode ShapeType = ShapeTypeCode.Rectangle;
        public float AreaYawDeg = 0f;

        [Header("Hotkeys / Modifiers")] public KeyCode UniformScaleModifier = KeyCode.LeftShift;
        public KeyCode RotateModifier = KeyCode.R;
        public float RotateSensitivityDegPerPx = 0.25f;
        public float RotateSnapDeg = 15f;
        public KeyCode RotateLeftKey = KeyCode.Q;
        public KeyCode RotateRightKey = KeyCode.E;

        [Header("Area Visuals")] public Color AreaColor = new(0f, 0.8f, 1f, 0.15f);
        public Color BorderColor = new(0f, 0.8f, 1f, 1f);
        public Color HandleColor = Color.white;
        public float HandleWorldRadius = 0.8f;
        public bool UseScreenSpaceHandles = true;
        public float HandleScreenRadiusPixels = 14f;
        public Vector2 HandleRadiusWorldClamp = new(0.4f, 6f);

        [Header("Sampling / Preview")] public float DensityPerKm2 = 80f;
        public float MinSeparation = 0f;
        public bool AutoPreviewOnChange = true;
        public int AutoPreviewDebounceMs = 80;

        public enum CountMode { ByDensity, FixedTotal }

        [Header("Placement Count")] public CountMode PlacementCountMode = CountMode.ByDensity;
        public int FixedTotalCount = 500;
        public bool StrictCount = false;
        [Min(0)] public int ExtraPasses = 3;

        [Header("Noise")] public NoiseSettings Noise;
        public int Seed = 12345;
        public bool UseLocalPositionsForNoise = false;

        [Header("Hotkeys")] public KeyCode NewRectKey = KeyCode.N;
        public KeyCode PreviewKey = KeyCode.P;

        [Header("Rendering (Preview)")] public Material PreviewMaterial;
        public float PreviewScreenRadiusPixels = 6f;
        public Transform ScaleCompensateRoot;
        public float PixelsPerDot = 2000f;
        public bool PixelSpaceCompensation = true;
        public float PixelRadiusCompMultiplier = 1f;
        public bool HandlePixelSpaceCompensation = true;
        public float HandlePixelRadiusCompMultiplier = 1f;

        [Tooltip("When resizing ellipse, keep the opposite handle fixed in world space.")]
        public bool EllipseOppositeHandleAnchored = true;

        public T_SharedPreviewPoints Shared => T_SharedPreviewPoints.Instance;

        private CoverageDistribution _coverage => CoverageDistribution.Instance;
        public CoverageDistribution Coverage => _coverage;

        // Toggle state for "Show Existing Empires": caches generated data so we can swap back
        private bool _showingExistingEmpires;
        private EmpireExpansionTree _cachedGeneratedTree;
        private List<Vector3> _cachedGeneratedPoints;
        private List<Vector2Int> _cachedGeneratedChunks;
        // Per-watchtower distinct color for sphere + outline gizmos (nodeId -> tower color)
        private readonly Dictionary<int, Color> _dbTowerColors = new();

        public Bounds AreaBounds { get; private set; }

        enum DragMode { None, Creating, Moving, ScaleNW, ScaleNE, ScaleSE, ScaleSW }

        DragMode _drag = DragMode.None;

        Vector3 _rectCenter;
        Vector2 _rectSize;

        Vector3 _dragStartWorld;
        Vector3 _rectStartCenter;

        int _scaleCornerIndex = -1;
        Vector3 _scaleAnchorWorld;

        // TEMP buffer only (generation), final points go into Shared
        readonly List<Vector3> _genTmp = new(8192);

        Plane _plane;

        // auto-regeneration debounce
        bool _dirtyDuringDrag;
        float _nextAutoGenTime;
        NoiseSettings _lastNoiseSettings;

        // coverage settings debounce (separate from drag debounce)
        CoverageSettings _lastCoverageSettings;
        bool _coverageSettingsDirty;
        float _nextCoverageGenTime;
        const float CoverageDebounceSeconds = 0.3f; // 300ms debounce for slider changes

        // expansion animation state (tower placement)
        bool _isAnimatingExpansion;
        int _animationPointIndex;
        float _nextAnimationTime;
        List<Vector3> _expansionSequence = new();
        bool _animationPaused;

        // chunk history animation state (full history with wars, dissolution, etc.)
        [SerializeField] AnimationPlaybackMode _animationPlaybackMode = AnimationPlaybackMode.Chunk;
        List<ExpansionHistory.HistoryFrame> _historyFrames = new();
        int _historyFrameIndex;
        HashSet<Vector2Int> _visibleChunksForAnimation;
        Dictionary<Vector2Int, int> _chunkOwnershipAtFrame = new();
        Dictionary<Vector2Int, HistoryEventType> _chunkLastEventType = new();
        Dictionary<int, Color> _empireIdToColor = new();
        Dictionary<int, Vector3> _capitalPositionsAtFrame = new();
        (Vector3 from, Vector3 to, int empireId)? _currentCapitalMovement = null;

        [Header("Empire Map")]
        [Tooltip("Fill opacity for the empire map overlay. Updated in real-time.")]
        [SerializeField] [Range(0f, 1f)] float _empireMapFillOpacity = 0.5f;

        [Tooltip("Show territory outline walls around watchtower regions.")]
        [SerializeField] bool _showTerritoryWalls = true;

        [Tooltip("Height of territory outline walls.")]
        [SerializeField] [Range(1f, 100f)] float _territoryWallHeight = 20f;

        [Tooltip("Thickness of territory outline walls.")]
        [SerializeField] [Range(1f, 20f)] float _territoryWallThickness = 4f;

        [Tooltip("Scale wall size with camera distance so they appear constant on screen.")]
        [SerializeField] bool _territoryWallScreenSpace = true;

        [Tooltip("Boost wall color intensity. 1 = original, >1 = more saturated/bright.")]
        [SerializeField] [Range(0.5f, 5f)] float _territoryWallColorIntensity = 1.4f;

        [Tooltip("Wall alpha/opacity.")]
        [SerializeField] [Range(0f, 1f)] float _territoryWallAlpha = 1f;

        [Header("Animation Display")]
        [Tooltip("Show chunk territory gizmos (colored squares). Toggle with C key.")]
        [SerializeField] bool _showChunkGizmos = true;

        [Tooltip("Update the empire map shader during animation playback. Toggle with M key. Can be slow.")]
        [SerializeField] bool _updateEmpireMapDuringAnimation = false;

        [Tooltip("Number of frames to skip per step when using . and , keys.\n1 = one frame at a time\n10 = skip 10 frames per step\n100 = fast scrubbing")]
        [SerializeField] [Range(1, 1000)] int _animationStepSize = 1;

        [Tooltip("Seconds between frames during auto-play (/ key).\n0.001 = very fast\n0.02 = fast (default for chunks)\n0.1 = default for towers\n0.5 = slow, watchable")]
        [SerializeField] [Range(0.001f, 1f)] float _animationPlaybackInterval = 0.02f;

        [Header("Animation Scrubber")]
        [Tooltip("Current frame in the animation. Drag to scrub through history.")]
        [SerializeField] int _currentAnimationFrame = 0;

        [Tooltip("Total frames in current animation (read-only).")]
        [SerializeField] int _totalAnimationFrames = 0;

        [Tooltip("Event type at current frame (read-only).")]
        [SerializeField] string _currentFrameInfo = "";

        // Track last frame value to detect inspector changes
        int _lastInspectorFrame = 0;

        bool _lastShowBuildings;
        bool _lastShowClaims;

        void OnEnable()
        {
            Instance = this;
            _plane = new Plane(Vector3.up, new Vector3(0, PlaneY, 0));
            ResetArea();


            _lastNoiseSettings = Noise.Clone();
            _lastCoverageSettings = ActiveCoverageSettings.Clone();
            _lastShowBuildings = ShowBuildings;
            _lastShowClaims = ShowClaims;

            T_WorldController.OnInitialized += WorldController_OnInitialized;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            T_WorldController.OnInitialized -= WorldController_OnInitialized;
        }

        private void WorldController_OnInitialized()
        {
            SetPlacementCountMode(PlacementCountMode);
        }

        /// <summary>
        /// Returns true if a UI input field currently has keyboard focus.
        /// When true, keyboard shortcuts should be suppressed so typing works.
        /// </summary>
        private static bool IsInputFieldFocused()
        {
            var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected == null) return false;
            return selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null;
        }

        void Update()
        {
            if (!IsActive) return;

            if (!EventSystem.current.IsPointerOverGameObject() && !IsInputFieldFocused())
            {
                if (Input.GetKeyDown(NewRectKey)) BeginNewRectangle();
                if (Input.GetKeyDown(PreviewKey)) GeneratePreview();

                if (Input.GetKeyDown(RotateLeftKey)) AreaYawDeg -= RotateSnapDeg;
                if (Input.GetKeyDown(RotateRightKey)) AreaYawDeg += RotateSnapDeg;

                if (Input.GetKeyDown(KeyCode.F1))
                {
                    if (T_PlacementUtilities.FindRegionBoundsForLocation(_rectCenter, out var regionId, out var regionBounds))
                    {
                        // region bounds found → use them
                        var min = regionBounds.Item1;
                        var max = regionBounds.Item2;

                        _rectCenter = (min + max) * 0.5f;
                        _rectSize = new Vector2(Mathf.Max(0.01f, max.x - min.x), Mathf.Max(0.01f, max.z - min.z));
                        AreaYawDeg = 0f; // align rectangle axis
                        UpdateBounds();
                        GeneratePreview();
                    }
                }

                if (Input.GetKeyDown(KeyCode.F2))
                {
                    if (T_PlacementUtilities.FindWorldBounds(out var worldBounds))
                    {
                        // region bounds found → use them
                        var min = worldBounds.Item1;
                        var max = worldBounds.Item2;

                        _rectCenter = (min + max) * 0.5f;
                        _rectSize = new Vector2(Mathf.Max(0.01f, max.x - min.x), Mathf.Max(0.01f, max.z - min.z));
                        AreaYawDeg = 0f; // align rectangle axis
                        UpdateBounds();
                        GeneratePreview();
                    }
                }
            }

            if (!_lastNoiseSettings.Equals(Noise))
            {
                _lastNoiseSettings = Noise.Clone();
                GeneratePreview();
            }

            // Coverage settings debounce - queue regeneration when settings change (only if auto-update enabled)
            if (_distribution == DistributionMode.Coverage && AutoUpdateOnSettingsChange && !ActiveCoverageSettings.Equals(_lastCoverageSettings))
            {
                _lastCoverageSettings = ActiveCoverageSettings.Clone();
                _coverageSettingsDirty = true;
                _nextCoverageGenTime = Time.realtimeSinceStartup + CoverageDebounceSeconds;
            }

            // Process coverage debounce timer
            if (_coverageSettingsDirty && Time.realtimeSinceStartup >= _nextCoverageGenTime)
            {
                _coverageSettingsDirty = false;
                GeneratePreview();
            }

            // ShowBuildings toggle change detection
            if (_distribution == DistributionMode.Coverage && ShowBuildings != _lastShowBuildings)
            {
                _lastShowBuildings = ShowBuildings;
                if (ShowBuildings && _coverage.ExistingBuildingPositions.Count == 0)
                    DetectCoverageExistingBuildings(); // subscribes to heavy tables + detects + updates visualization
                else
                    UpdateBuildingVisualization();
            }

            // ShowClaims toggle change detection
            if (_distribution == DistributionMode.Coverage && ShowClaims != _lastShowClaims)
            {
                _lastShowClaims = ShowClaims;
                UpdateClaimVisualization();
            }

            // Expansion animation controls (using keys that don't conflict with camera movement)
            if (_distribution == DistributionMode.Coverage && !EventSystem.current.IsPointerOverGameObject() && !IsInputFieldFocused())
            {
                var hasAnimationData = GetAnimationMaxCount() > 0;

                // Slash (/): Play/Pause animation
                if (Input.GetKeyDown(KeyCode.Slash) && hasAnimationData)
                {
                    if (_isAnimatingExpansion)
                    {
                        _animationPaused = !_animationPaused;
                    }
                    else
                    {
                        StartExpansionAnimation();
                    }
                }

                // Backspace: Reset animation to beginning
                if (Input.GetKeyDown(KeyCode.Backspace) && hasAnimationData)
                {
                    ResetExpansionAnimation();
                }

                // Period (.): Step forward
                if (Input.GetKeyDown(KeyCode.Period) && hasAnimationData)
                {
                    StepAnimationForward();
                }

                // Comma (,): Step backward
                if (Input.GetKeyDown(KeyCode.Comma) && hasAnimationData)
                {
                    StepAnimationBackward();
                }

                // Escape: Stop animation and show all
                if (Input.GetKeyDown(KeyCode.Escape) && _isAnimatingExpansion)
                {
                    StopExpansionAnimation();
                }

                // Tab: Toggle between tower animation and chunk animation mode
                if (Input.GetKeyDown(KeyCode.Tab))
                {
                    _animationPlaybackMode = _animationPlaybackMode == AnimationPlaybackMode.Chunk
                        ? AnimationPlaybackMode.Tower
                        : AnimationPlaybackMode.Chunk;
                    var isChunkMode = _animationPlaybackMode == AnimationPlaybackMode.Chunk;
                    _totalAnimationFrames = isChunkMode ? _historyFrames.Count : _expansionSequence.Count;
                    Debug.Log($"[T_NoiseAreaTool] Animation mode: {(isChunkMode ? "Chunk history (wars, dissolution)" : "Tower placement")} - {_totalAnimationFrames} frames");
                    ResetExpansionAnimation();
                }

                // C: Toggle chunk gizmo visibility
                if (Input.GetKeyDown(KeyCode.C))
                {
                    _showChunkGizmos = !_showChunkGizmos;
                    Debug.Log($"[T_NoiseAreaTool] Chunk gizmos: {(_showChunkGizmos ? "ON" : "OFF")}");
                }

                // M: Toggle empire map updates during animation
                if (Input.GetKeyDown(KeyCode.M))
                {
                    _updateEmpireMapDuringAnimation = !_updateEmpireMapDuringAnimation;
                    Debug.Log($"[T_NoiseAreaTool] Empire map animation: {(_updateEmpireMapDuringAnimation ? "ON" : "OFF")}");
                }
            }

            // Process expansion animation playback
            if (_isAnimatingExpansion && !_animationPaused)
            {
                if (Time.realtimeSinceStartup >= _nextAnimationTime)
                {
                    IncrementAnimationIndex();
                    _nextAnimationTime = Time.realtimeSinceStartup + _animationPlaybackInterval;

                    UpdateAnimationDisplay();

                    if (GetAnimationCurrentIndex() >= GetAnimationMaxCount())
                    {
                        _isAnimatingExpansion = false;
                    }
                }
            }

            // Detect inspector slider changes and update animation
            if (_currentAnimationFrame != _lastInspectorFrame)
            {
                _lastInspectorFrame = _currentAnimationFrame;
                var maxCount = GetAnimationMaxCount();
                _currentAnimationFrame = Mathf.Clamp(_currentAnimationFrame, 0, maxCount);

                if (_animationPlaybackMode == AnimationPlaybackMode.Chunk)
                    _historyFrameIndex = _currentAnimationFrame;
                else
                    _animationPointIndex = _currentAnimationFrame;

                _isAnimatingExpansion = true;
                _animationPaused = true;
                UpdateAnimationDisplay();
            }

            var prevCenter = _rectCenter;
            var prevSize = _rectSize;
            var prevYaw = AreaYawDeg;

            if (!EventSystem.current.IsPointerOverGameObject())
                HandleMouse();

            UpdateBounds();

            if (AutoPreviewOnChange && Application.isPlaying)
            {
                if (prevCenter != _rectCenter || prevSize != _rectSize || Mathf.Abs(prevYaw - AreaYawDeg) > 0.001f)
                {
                    _dirtyDuringDrag = true;
                    _nextAutoGenTime = Time.realtimeSinceStartup + (AutoPreviewDebounceMs / 1000f);
                }

                if (_dirtyDuringDrag && Time.realtimeSinceStartup >= _nextAutoGenTime)
                {
                    _dirtyDuringDrag = false;
                    GeneratePreview();
                }
            }

        }

        void OnDrawGizmos()
        {
            if (!Application.isPlaying) return;
            if (!IsActive) return;
            if (T_WorldControllerConnection.CurrentScene?.Id != T_WorldControllerSceneId.WorldController) return;

            // Local helper to fetch world-space handle radius using the static util.
            float HR(Vector3 p)
            {
                return T_ToolCommon.GetHandleRadiusWorldAt(
                    p,
                    Cam,
                    UseScreenSpaceHandles,
                    HandleWorldRadius,
                    HandleScreenRadiusPixels,
                    HandlePixelSpaceCompensation,
                    HandlePixelRadiusCompMultiplier,
                    HandleRadiusWorldClamp,
                    T_ToolCommon.GetScaleCompensation(ScaleCompensateRoot)
                );
            }

            Gizmos.color = AreaColor;
            if (ShapeType == ShapeTypeCode.Rectangle)
            {
                var c = GetCorners();
                DrawAreaFill(c);

                Gizmos.color = BorderColor;
                for (var i = 0; i < 4; i++) Gizmos.DrawLine(c[i], c[(i + 1) % 4]);

                Gizmos.color = HandleColor;
                for (var i = 0; i < 4; i++) Gizmos.DrawSphere(c[i], HR(c[i]));
            }
            else
            {
                var steps = 64;
                var rot = Quaternion.Euler(0f, AreaYawDeg, 0f);
                var hx = _rectSize.x * 0.5f;
                var hz = _rectSize.y * 0.5f;

                Vector3 P(int k)
                {
                    var t = (k % steps) * (Mathf.PI * 2f / steps);
                    var p = new Vector3(Mathf.Cos(t) * hx, 0, Mathf.Sin(t) * hz);
                    return _rectCenter + rot * p + Vector3.up * (PlaneY - _rectCenter.y);
                }

                Gizmos.color = BorderColor;
                var last = P(0);
                for (var i = 1; i <= steps; i++)
                {
                    var p = P(i);
                    Gizmos.DrawLine(last, p);
                    last = p;
                }

                Gizmos.color = HandleColor;
                var pts = new[]
                {
                    new Vector3(-hx, 0, 0), new Vector3(hx, 0, 0), new Vector3(0, 0, -hz), new Vector3(0, 0, hz)
                };
                foreach (var lp in pts)
                {
                    var w = _rectCenter + rot * lp;
                    Gizmos.DrawSphere(w, HR(w));
                }
            }

            // Sync empire map opacity in real-time from inspector slider
            var mapRenderer = GlobalWorldMapRenderer.Instance;
            if (mapRenderer != null && mapRenderer.EmpireRend_Data != null && mapRenderer.EmpireRend_Data.enabled)
                ApplyEmpireMapOpacity(mapRenderer);

            // Claim exclusion radius visualization
            DrawClaimExclusionGizmos();

            // Empire Growth visualization
            DrawEmpireGizmos();
        }

        /// <summary>
        /// Draw exclusion radius circles around existing claims when ShowClaims is on
        /// and MinDistanceFromClaims is set.
        /// </summary>
        private void DrawClaimExclusionGizmos()
        {
            if (!ShowClaims) return;
            if (_coverage?.ExistingClaimPositions == null || _coverage.ExistingClaimPositions.Count == 0) return;

            var minDist = ActiveCoverageSettings.MinDistanceFromClaims;
            if (minDist <= 0) return;

            // Convert large hex tile distance to world units (same formula as GetMinClaimDistanceSquared)
            var worldRadius = minDist * 2f * HexMetrics.TerrainInnerRadius;

            var exclusionColor = new Color(0f, 1f, 1f, 0.3f); // Cyan, semi-transparent
            Gizmos.color = exclusionColor;

            const int segments = 48;
            foreach (var claimPos in _coverage.ExistingClaimPositions)
            {
                var y = claimPos.y + 2f; // Slightly above terrain
                var prev = new Vector3(claimPos.x + worldRadius, y, claimPos.z);
                for (var i = 1; i <= segments; i++)
                {
                    var angle = (float)i / segments * Mathf.PI * 2f;
                    var next = new Vector3(
                        claimPos.x + Mathf.Cos(angle) * worldRadius,
                        y,
                        claimPos.z + Mathf.Sin(angle) * worldRadius
                    );
                    Gizmos.DrawLine(prev, next);
                    prev = next;
                }
            }
        }

        /// <summary>
        /// Draw empire visualization using Gizmos (visible in Scene/Game view with Gizmos enabled).
        /// </summary>
        private void DrawEmpireGizmos()
        {
            if (_distribution != DistributionMode.Coverage) return;
            if (_coverage?.EmpireTree == null) return;

            var tree = _coverage.EmpireTree;
            if (tree.AllNodes.Count == 0) return;

            // Animation filtering: only show nodes up to current animation index
            // In chunk mode, visibleChunks is unused; NodeIsVisible uses _capitalPositionsAtFrame instead
            var generatedChunks = _coverage.GeneratedChunks;
            HashSet<Vector2Int> visibleChunks = null;
            if (_isAnimatingExpansion
                && _animationPlaybackMode != AnimationPlaybackMode.Chunk
                && _animationPointIndex < generatedChunks.Count)
            {
                visibleChunks = new HashSet<Vector2Int>();
                for (var i = 0; i < _animationPointIndex && i < generatedChunks.Count; i++)
                {
                    visibleChunks.Add(generatedChunks[i]);
                }
            }

            // Pre-calculate generation depth for each node if using generation colors
            var nodeGenerations = new Dictionary<int, int>();
            if (ActiveCoverageSettings.ColorByGeneration)
            {
                foreach (var node in tree.AllNodes)
                {
                    var depth = 0;
                    var current = node;
                    while (current.SpawnedFrom != null)
                    {
                        depth++;
                        current = current.SpawnedFrom;
                    }
                    nodeGenerations[node.Id] = depth;
                }
            }

            var distinctColors = GenerateDistinctColors(tree.AllNodes.Count);

            // Get land chunks for filtering (only draw nodes that have land chunks, matching coverage points)
            var landChunks = _coverage.LandChunksSet;

            // Helper to check if a node has land chunks
            bool NodeHasLandChunks(EmpireExpansionTree.Node node) =>
                node.OwnedChunks.Any(c => landChunks.Contains(c));

            // Helper to check if a node is visible in current animation state
            bool NodeIsVisible(EmpireExpansionTree.Node node)
            {
                // Chunk mode: empire is visible once it has spawned (tracked by capital positions)
                if (_animationPlaybackMode == AnimationPlaybackMode.Chunk && _isAnimatingExpansion)
                    return _capitalPositionsAtFrame.ContainsKey(node.Id);
                // Tower mode: empire is visible once its chunk appears in the expansion sequence
                return visibleChunks == null || visibleChunks.Contains(node.Chunk);
            }

            // Helper to get color for a node
            Color GetNodeColor(EmpireExpansionTree.Node node)
            {
                if (ActiveCoverageSettings.ColorByGeneration && nodeGenerations.TryGetValue(node.Id, out var depth))
                {
                    return GetGenerationColor(depth);
                }
                // Use graph-colored assigned color if available (ensures adjacent empires have different colors)
                if (node.Color != Color.white)
                {
                    return node.Color;
                }
                // Fallback to distinct colors by ID
                return distinctColors[node.Id % distinctColors.Length];
            }

            // Draw empire nodes (large spheres for visibility from distance)
            // Use the EXACT same positions as _coveragePoints to guarantee alignment with yellow dots
            if (ActiveCoverageSettings.ShowEmpireNodes)
            {
                // Build a mapping from empire to its position in GeneratedPoints
                // GeneratedPoints is the SAME list that gets passed to T_SharedPreviewPoints
                var generatedPoints = _coverage.GeneratedPoints;

                // Create chunk-to-index lookup from generated data
                var chunkToIndex = new Dictionary<Vector2Int, int>();
                for (var i = 0; i < generatedChunks.Count && i < generatedPoints.Count; i++)
                {
                    chunkToIndex[generatedChunks[i]] = i;
                }

                foreach (var node in tree.AllNodes)
                {
                    // Skip nodes without land chunks (they don't have coverage points)
                    if (!NodeHasLandChunks(node)) continue;
                    // Skip nodes not yet visible in animation
                    if (!NodeIsVisible(node)) continue;

                    // Use the EXACT position from GeneratedPoints - guarantees match with yellow dots
                    if (!chunkToIndex.TryGetValue(node.Chunk, out var pointIndex))
                        continue;

                    var pos = generatedPoints[pointIndex];

                    // When showing existing empires, use per-tower color for spheres
                    var sphereColor = (_showingExistingEmpires && _dbTowerColors.TryGetValue(node.Id, out var twc))
                        ? twc : GetNodeColor(node);

                    Gizmos.color = sphereColor;
                    var size = node.IsMother ? 80f : 40f; // Large enough to see from world map distance
                    Gizmos.DrawWireSphere(pos + Vector3.up * 10f, size);

                    // Draw solid sphere inside for better visibility
                    var solidColor = sphereColor;
                    solidColor.a = 0.3f;
                    Gizmos.color = solidColor;
                    Gizmos.DrawSphere(pos + Vector3.up * 10f, size * 0.5f);
                }
            }

            // Draw chunk-sequence paths (terrain-following grid paths)
            if (ActiveCoverageSettings.ShowSpawnPaths && ActiveCoverageSettings.ShowChunkSequencePaths)
            {
                foreach (var path in tree.SpawnPaths)
                {
                    if (path.ChunkSequence == null || path.ChunkSequence.Count < 2) continue;
                    // Skip paths to nodes not yet visible in animation
                    if (!NodeIsVisible(path.ToNode)) continue;

                    Gizmos.color = GetNodeColor(path.ToNode);
                    for (var i = 1; i < path.ChunkSequence.Count; i++)
                    {
                        var from = _coverage.GetChunkWorldPosition(path.ChunkSequence[i - 1]);
                        var to = _coverage.GetChunkWorldPosition(path.ChunkSequence[i]);
                        // Elevate lines for visibility
                        Gizmos.DrawLine(from + Vector3.up * 15f, to + Vector3.up * 15f);
                    }
                }
            }

            // Draw direct parent-child connection lines (straight lines)
            // Only draw for nodes that have land chunks
            if (ActiveCoverageSettings.ShowSpawnPaths && ActiveCoverageSettings.ShowDirectParentChildLines)
            {
                foreach (var node in tree.AllNodes)
                {
                    // Skip nodes without land chunks
                    if (!NodeHasLandChunks(node)) continue;
                    // Skip nodes not yet visible in animation
                    if (!NodeIsVisible(node)) continue;

                    if (node.SpawnedFrom != null && NodeHasLandChunks(node.SpawnedFrom) && NodeIsVisible(node.SpawnedFrom))
                    {
                        Gizmos.color = GetNodeColor(node);
                        // Use chunk centers for consistency
                        var from = _coverage.GetChunkWorldPosition(node.SpawnedFrom.Chunk) + Vector3.up * 20f;
                        var to = _coverage.GetChunkWorldPosition(node.Chunk) + Vector3.up * 20f;
                        // Draw multiple lines for thickness effect
                        Gizmos.DrawLine(from, to);
                        Gizmos.DrawLine(from + Vector3.right * 2f, to + Vector3.right * 2f);
                        Gizmos.DrawLine(from + Vector3.forward * 2f, to + Vector3.forward * 2f);
                    }
                }
            }

            // Draw chokepoints (yellow cubes)
            if (ActiveCoverageSettings.ShowChokepoints && tree.ChokepointChunks != null)
            {
                Gizmos.color = Color.yellow;
                foreach (var chunk in tree.ChokepointChunks)
                {
                    var pos = _coverage.GetChunkWorldPosition(chunk);
                    Gizmos.DrawWireCube(pos + Vector3.up * 5f, Vector3.one * 30f);
                }
            }

            // Draw owned chunks for each empire (debug visualization)
            // This shows the actual chunk boundaries that ChunkToEmpire tracks
            if (ActiveCoverageSettings.ShowOwnedChunks)
            {
                // Use cached chunk size (computed once during Calculate() from known-adjacent chunks)
                var chunkSize = _coverage.ChunkWorldSize;

                // Draw chunks only if gizmos are visible
                if (_showChunkGizmos)
                {
                    // In chunk animation mode, iterate over visible chunks from history
                    // Otherwise iterate over final state from ChunkToEmpire
                    IEnumerable<Vector2Int> chunksToIterate;
                    if (_animationPlaybackMode == AnimationPlaybackMode.Chunk && _isAnimatingExpansion && _visibleChunksForAnimation != null)
                    {
                        chunksToIterate = _visibleChunksForAnimation;
                    }
                    else
                    {
                        chunksToIterate = tree.ChunkToEmpire.Keys;
                    }

                    foreach (var chunk in chunksToIterate)
                    {
                        Color color;

                        if (_animationPlaybackMode == AnimationPlaybackMode.Chunk && _isAnimatingExpansion && _chunkOwnershipAtFrame.TryGetValue(chunk, out var ownerId))
                        {
                            // Chunk animation mode: use ownership at current animation frame
                            if (_empireIdToColor.TryGetValue(ownerId, out var empireColor))
                            {
                                color = empireColor;
                            }
                            else
                            {
                                color = Color.gray; // Fallback if empire not found
                            }

                            // Modify color based on event type
                            if (_chunkLastEventType.TryGetValue(chunk, out var eventType))
                            {
                                switch (eventType)
                                {
                                    case HistoryEventType.WarConquest:
                                        // War conquest = red tint
                                        color = Color.Lerp(color, Color.red, 0.5f);
                                        break;
                                    case HistoryEventType.Dissolution:
                                        // Dissolution = white tint
                                        color = Color.Lerp(color, Color.white, 0.4f);
                                        break;
                                    case HistoryEventType.EnclaveRemoved:
                                        // Enclave = cyan tint
                                        color = Color.Lerp(color, Color.cyan, 0.4f);
                                        break;
                                }
                            }
                        }
                        else
                        {
                            // Non-animation or tower mode: use final ownership from ChunkToEmpire
                            if (!tree.ChunkToEmpire.TryGetValue(chunk, out var empire)) continue;

                            // In tower animation mode, skip chunks owned by empires not yet visible
                            if (_animationPlaybackMode != AnimationPlaybackMode.Chunk && !NodeIsVisible(empire)) continue;

                            color = empire.Color != Color.white ? empire.Color : GetNodeColor(empire);
                        }

                        color.a = 0.7f;
                        Gizmos.color = color;

                        var pos = _coverage.GetChunkWorldPosition(chunk);

                        // Draw flat wire rect around chunk at fixed height
                        var halfX = _coverage.ChunkWorldSizeX * 0.45f;
                        var halfZ = _coverage.ChunkWorldSizeZ * 0.45f;
                        var y = 1f;
                        Gizmos.DrawLine(new Vector3(pos.x - halfX, y, pos.z - halfZ),
                                        new Vector3(pos.x + halfX, y, pos.z - halfZ));
                        Gizmos.DrawLine(new Vector3(pos.x + halfX, y, pos.z - halfZ),
                                        new Vector3(pos.x + halfX, y, pos.z + halfZ));
                        Gizmos.DrawLine(new Vector3(pos.x + halfX, y, pos.z + halfZ),
                                        new Vector3(pos.x - halfX, y, pos.z + halfZ));
                        Gizmos.DrawLine(new Vector3(pos.x - halfX, y, pos.z + halfZ),
                                        new Vector3(pos.x - halfX, y, pos.z - halfZ));
                    }
                }
            }

            // Draw per-watchtower territory outlines as solid cubes when showing existing empires
            if (_showTerritoryWalls && _showingExistingEmpires && ActiveCoverageSettings.ShowOwnedChunks)
            {
                var outHalfX = _coverage.ChunkWorldSizeX * 0.5f;
                var outHalfZ = _coverage.ChunkWorldSizeZ * 0.5f;
                var camPos = Cam != null ? Cam.transform.position : Vector3.zero;

                foreach (var node in tree.AllNodes)
                {
                    if (node.OwnedChunks.Count == 0) continue;

                    var outlineColor = _dbTowerColors.TryGetValue(node.Id, out var tc) ? tc : node.Color;
                    // Boost saturation and brightness by intensity slider
                    Color.RGBToHSV(outlineColor, out var oh, out var os, out var ov);
                    outlineColor = Color.HSVToRGB(oh, Mathf.Min(os * _territoryWallColorIntensity, 1f), Mathf.Min(ov * _territoryWallColorIntensity, 1f));
                    outlineColor.a = _territoryWallAlpha;
                    Gizmos.color = outlineColor;

                    foreach (var chunk in node.OwnedChunks)
                    {
                        var pos = _coverage.GetChunkWorldPosition(chunk);

                        // Screen-space: scale wall dimensions by camera distance
                        var wh = _territoryWallHeight;
                        var wt = _territoryWallThickness;
                        if (_territoryWallScreenSpace && Cam != null)
                        {
                            var dist = Vector3.Distance(camPos, pos);
                            var scale = dist * 0.002f; // tuned so defaults look similar at mid-range
                            wh *= scale;
                            wt *= scale;
                        }

                        var y = wh * 0.5f;

                        // Draw solid cube wall on each exposed edge.
                        // X-facing walls extend by wt to overlap at corners with Z-facing walls.
                        if (!node.OwnedChunks.Contains(new Vector2Int(chunk.x + 1, chunk.y)))
                            Gizmos.DrawCube(new Vector3(pos.x + outHalfX, y, pos.z),
                                            new Vector3(wt, wh, outHalfZ * 2f + wt));
                        if (!node.OwnedChunks.Contains(new Vector2Int(chunk.x - 1, chunk.y)))
                            Gizmos.DrawCube(new Vector3(pos.x - outHalfX, y, pos.z),
                                            new Vector3(wt, wh, outHalfZ * 2f + wt));
                        if (!node.OwnedChunks.Contains(new Vector2Int(chunk.x, chunk.y + 1)))
                            Gizmos.DrawCube(new Vector3(pos.x, y, pos.z + outHalfZ),
                                            new Vector3(outHalfX * 2f + wt, wh, wt));
                        if (!node.OwnedChunks.Contains(new Vector2Int(chunk.x, chunk.y - 1)))
                            Gizmos.DrawCube(new Vector3(pos.x, y, pos.z - outHalfZ),
                                            new Vector3(outHalfX * 2f + wt, wh, wt));
                    }
                }
            }

            // Draw capital movement line if we're animating a capital movement event
            if (_currentCapitalMovement.HasValue)
            {
                var (from, to, empireId) = _currentCapitalMovement.Value;

                // Get empire color or use magenta as fallback
                var color = _empireIdToColor.TryGetValue(empireId, out var c) ? c : Color.magenta;

                // Draw line from old to new position
                Gizmos.color = color;
                var elevatedFrom = from + Vector3.up * 50f;
                var elevatedTo = to + Vector3.up * 50f;

                // Draw thick line (multiple parallel lines)
                for (var i = -2; i <= 2; i++)
                {
                    for (var j = -2; j <= 2; j++)
                    {
                        var offset = new Vector3(i * 3f, 0, j * 3f);
                        Gizmos.DrawLine(elevatedFrom + offset, elevatedTo + offset);
                    }
                }

                // Draw spheres at old and new positions
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(elevatedFrom, 60f); // Old position - red

                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(elevatedTo, 60f); // New position - green

                // Draw arrow head at new position
                var direction = (to - from).normalized;
                var arrowSize = 40f;
                var arrowPos = elevatedTo - direction * arrowSize;
                Gizmos.color = color;
                Gizmos.DrawLine(elevatedTo, arrowPos + Vector3.Cross(direction, Vector3.up) * arrowSize * 0.5f);
                Gizmos.DrawLine(elevatedTo, arrowPos - Vector3.Cross(direction, Vector3.up) * arrowSize * 0.5f);
            }
        }

        /// <summary>
        /// Get color based on generation depth in the empire tree.
        /// Mothers (gen 0) = Red, Children (gen 1) = Orange, Grandchildren (gen 2) = Yellow, etc.
        /// </summary>
        private static Color GetGenerationColor(int depth)
        {
            var generationColors = new Color[]
            {
                Color.red,                      // Gen 0: Mothers
                new Color(1f, 0.5f, 0f),        // Gen 1: Children (Orange)
                Color.yellow,                   // Gen 2: Grandchildren
                Color.green,                    // Gen 3
                Color.cyan,                     // Gen 4
                Color.blue,                     // Gen 5
                Color.magenta,                  // Gen 6
                new Color(1f, 0.5f, 1f),        // Gen 7: Pink
            };
            return generationColors[depth % generationColors.Length];
        }

        /// <summary>
        /// Generate visually distinct colors for empires.
        /// </summary>
        private static Color[] GenerateDistinctColors(int count)
        {
            var colors = new Color[Mathf.Max(count, 1)];
            for (var i = 0; i < colors.Length; i++)
            {
                // Use golden ratio for well-distributed hues
                var hue = (i * 0.618033988749895f) % 1f;
                colors[i] = Color.HSVToRGB(hue, 0.7f, 0.9f);
            }
            return colors;
        }

        // ---------- PUBLIC ----------
        public void GeneratePreview()
        {
            if (Shared == null) return;

            if (_rectSize.x <= 0.001f || _rectSize.y <= 0.001f)
            {
                Shared.Clear();
                return;
            }

            // Branch based on distribution mode
            if (Distribution == DistributionMode.Coverage)
            {
                GenerateCoveragePreview();
                return;
            }

            _genTmp.Clear();

            // target count
            var areaSqKm = (_rectSize.x * _rectSize.y) / (UnitsPerKm * UnitsPerKm);
            var targetCount = PlacementCountMode == CountMode.ByDensity
                ? Mathf.Max(1, Mathf.RoundToInt(DensityPerKm2 * areaSqKm))
                : Mathf.Max(0, FixedTotalCount);
            if (targetCount == 0)
            {
                Shared.Clear();
                return;
            }

            // corners / helpers
            var corners = GetCorners();

            Bounds AABBFromCorners(Vector3[] c)
            {
                var minX = Mathf.Min(Mathf.Min(c[0].x, c[1].x), Mathf.Min(c[2].x, c[3].x));
                var maxX = Mathf.Max(Mathf.Max(c[0].x, c[1].x), Mathf.Max(c[2].x, c[3].x));
                var minZ = Mathf.Min(Mathf.Min(c[0].z, c[1].z), Mathf.Min(c[2].z, c[3].z));
                var maxZ = Mathf.Max(Mathf.Max(c[0].z, c[1].z), Mathf.Max(c[2].z, c[3].z));
                var center = new Vector3((minX + maxX) * 0.5f, PlaneY, (minZ + maxZ) * 0.5f);
                var size = new Vector3(Mathf.Max(0.0001f, maxX - minX), 0.01f, Mathf.Max(0.0001f, maxZ - minZ));
                return new Bounds(center, size);
            }

            bool InsideShape(Vector3 world)
            {
                var rotInv = Quaternion.Euler(0f, -AreaYawDeg, 0f);
                var p = rotInv * (world - _rectCenter);
                var hx = _rectSize.x * 0.5f;
                var hz = _rectSize.y * 0.5f;
                if (ShapeType == ShapeTypeCode.Rectangle) return Mathf.Abs(p.x) <= hx && Mathf.Abs(p.z) <= hz;

                hx = Mathf.Max(1e-5f, hx);
                hz = Mathf.Max(1e-5f, hz);
                var nx = p.x / hx;
                var nz = p.z / hz;
                return (nx * nx + nz * nz) <= 1f;
            }

            var gridCols = Mathf.CeilToInt(Mathf.Sqrt(targetCount));
            var gridRows = Mathf.CeilToInt((float)targetCount / Mathf.Max(1, gridCols));

            var aabb = AABBFromCorners(corners);
            var min = new Vector3(aabb.min.x, PlaneY, aabb.min.z);
            var max = new Vector3(aabb.max.x, PlaneY, aabb.max.z);
            var cell = new Vector2(
                Mathf.Max(0.01f, (max.x - min.x) / gridCols),
                Mathf.Max(0.01f, (max.z - min.z) / gridRows)
            );

            var rand = new System.Random(Seed);

            // local separation for generation phase
            var useSep = MinSeparation > 0f;
            var sep = Mathf.Max(0.0001f, MinSeparation);
            var sepSqr = sep * sep;
            Dictionary<(int, int), List<Vector2>> grid = null;
            (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / sep), Mathf.FloorToInt(z / sep));

            bool Accept(Vector2 p)
            {
                if (!useSep) return true;
                var k = Key(p.x, p.y);
                for (var dz = -1; dz <= 1; dz++)
                    for (var dx = -1; dx <= 1; dx++)
                    {
                        var nk = (k.Item1 + dx, k.Item2 + dz);
                        if (grid!.TryGetValue(nk, out var list))
                        {
                            for (var i = 0; i < list.Count; i++)
                                if ((p - list[i]).sqrMagnitude < sepSqr)
                                    return false;
                        }
                    }

                (grid!.TryGetValue(k, out var bucket) ? bucket : grid[k] = new()).Add(p);
                return true;
            }

            if (useSep) grid = new Dictionary<(int, int), List<Vector2>>(1024);

            void PassSample()
            {
                for (var r = 0; r < gridRows && _genTmp.Count < targetCount; r++)
                    for (var c = 0; c < gridCols && _genTmp.Count < targetCount; c++)
                    {
                        var jx = (float)rand.NextDouble();
                        var jz = (float)rand.NextDouble();
                        var x = min.x + (c + jx) * cell.x;
                        var z = min.z + (r + jz) * cell.y;

                        var wp = new Vector3(x, PlaneY, z);
                        if (!InsideShape(wp)) continue;

                        float nx, nz;
                        if (UseLocalPositionsForNoise)
                        {
                            // rotate into local frame so noise stays aligned to shape, not world
                            var rotInv = Quaternion.Euler(0f, -AreaYawDeg, 0f);
                            var local = rotInv * (wp - _rectCenter);
                            nx = local.x;
                            nz = local.z;
                        }
                        else
                        {
                            nx = x;
                            nz = z;
                        }

                        var n = NoiseSampler.SampleNoise(nx, nz, Noise);
                        if (n < Noise.NoiseThresholdBottom || n > Noise.NoiseThresholdTop) continue;

                        var p2 = new Vector2(x, z);
                        if (!Accept(p2)) continue;

                        _genTmp.Add(wp);
                    }
            }

            PassSample();
            if (StrictCount && _genTmp.Count < targetCount)
            {
                var extra = Mathf.Max(1, ExtraPasses);
                for (var i = 0; i < extra && _genTmp.Count < targetCount; i++) PassSample();
            }

            // publish to shared store
            Shared.ReplaceWith(_genTmp);
        }

        /// <summary>
        /// Generate preview using coverage distribution.
        /// </summary>
        private void GenerateCoveragePreview()
        {
            // Stop any running animation
            _isAnimatingExpansion = false;
            _animationPaused = false;

            // Clear "show existing" toggle; new generation replaces everything
            _showingExistingEmpires = false;
            _cachedGeneratedTree = null;
            _cachedGeneratedPoints = null;
            _cachedGeneratedChunks = null;
            _dbTowerColors.Clear();
            OnCoverageRegenerated?.Invoke();

            // Configure coverage helper
            _coverage.Settings = ActiveCoverageSettings;
            _coverage.AreaBounds = AreaBounds;

            // Calculate coverage points
            _coverage.Calculate();

            // Update settings snapshot so auto-update (if enabled later) doesn't see stale diff
            _lastCoverageSettings = ActiveCoverageSettings.Clone();

            // Cache expansion sequence for animation (tower placement mode)
            _expansionSequence = new List<Vector3>(_coverage.ExpansionSequence);

            // Cache full history frames for animation (chunk history mode)
            _historyFrames = _coverage.EmpireHistory?.Frames != null
                ? new List<ExpansionHistory.HistoryFrame>(_coverage.EmpireHistory.Frames)
                : new List<ExpansionHistory.HistoryFrame>();

            // Cache empire ID to color mapping for chunk animation
            _empireIdToColor.Clear();
            Color[] distinctColors = null;
            if (_coverage.EmpireTree != null)
            {
                distinctColors = GenerateDistinctColors(_coverage.EmpireTree.AllNodes.Count);
                foreach (var empire in _coverage.EmpireTree.AllNodes)
                {
                    // Use empire's assigned color if available, otherwise fall back to distinct color by ID
                    var color = empire.Color != Color.white
                        ? empire.Color
                        : distinctColors[empire.Id % distinctColors.Length];
                    _empireIdToColor[empire.Id] = color;
                }
            }

            // Safety net: assign fallback colors for dissolved empires referenced in history
            // (empires removed from AllNodes during dissolution still need colors for animation)
            if (distinctColors != null)
            {
                foreach (var frame in _historyFrames)
                {
                    if (frame.EventType == HistoryEventType.NewEmpire
                        && !_empireIdToColor.ContainsKey(frame.OwnerEmpireId))
                    {
                        _empireIdToColor[frame.OwnerEmpireId] =
                            distinctColors[frame.OwnerEmpireId % distinctColors.Length];
                    }
                }
            }

            // Update inspector fields for animation scrubber
            _totalAnimationFrames = _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrames.Count : _expansionSequence.Count;
            _currentAnimationFrame = 0;
            _lastInspectorFrame = 0;
            _currentFrameInfo = "Ready - press / to play or . to step";

            // Update shared preview points (show all)
            // EmpireGrowth uses ReplaceWithRaw to avoid snapping points away from chunk centers
            Shared.ReplaceWithRaw(_coverage.GeneratedPoints);

            // Update building visualization
            UpdateBuildingVisualization();

            // Auto-update empire map renderer after generation
            UpdateGameEmpireRenderer();
        }

        /// <summary>
        /// Start expansion animation from the beginning.
        /// </summary>
        private void StartExpansionAnimation()
        {
            var maxCount = _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrames.Count : _expansionSequence.Count;
            if (maxCount == 0)
                return;

            _animationPointIndex = 0;
            _historyFrameIndex = 0;
            _isAnimatingExpansion = true;
            _animationPaused = false;
            _nextAnimationTime = Time.realtimeSinceStartup;

            // Start with empty preview
            Shared.ReplaceWith(new List<Vector3>());
            _visibleChunksForAnimation = new HashSet<Vector2Int>();
            _chunkOwnershipAtFrame.Clear();
            _chunkLastEventType.Clear();
        }

        /// <summary>
        /// Reset animation to beginning without starting playback.
        /// </summary>
        private void ResetExpansionAnimation()
        {
            _animationPointIndex = 0;
            _historyFrameIndex = 0;
            _animationPaused = true;
            _isAnimatingExpansion = true;
            _visibleChunksForAnimation = new HashSet<Vector2Int>();
            _chunkOwnershipAtFrame.Clear();
            _chunkLastEventType.Clear();
            UpdateAnimationDisplay();
        }

        /// <summary>
        /// Stop animation and show all points.
        /// </summary>
        private void StopExpansionAnimation()
        {
            _isAnimatingExpansion = false;
            _animationPaused = false;
            _visibleChunksForAnimation = null; // Show all chunks in gizmos

            // Show all points using ReplaceWithRaw to avoid snapping points away from chunk centers
            Shared.ReplaceWithRaw(_coverage.GeneratedPoints);
        }

        /// <summary>
        /// Step animation forward by step size (tower or history frame depending on mode).
        /// </summary>
        private void StepAnimationForward()
        {
            var maxCount = _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrames.Count : _expansionSequence.Count;
            var currentIndex = _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrameIndex : _animationPointIndex;

            if (currentIndex < maxCount)
            {
                var newIndex = Mathf.Min(currentIndex + _animationStepSize, maxCount);
                if (_animationPlaybackMode == AnimationPlaybackMode.Chunk)
                    _historyFrameIndex = newIndex;
                else
                    _animationPointIndex = newIndex;

                _isAnimatingExpansion = true;
                _animationPaused = true;
                UpdateAnimationDisplay();
            }
        }

        /// <summary>
        /// Step animation backward by step size (tower or history frame depending on mode).
        /// </summary>
        private void StepAnimationBackward()
        {
            var currentIndex = _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrameIndex : _animationPointIndex;

            if (currentIndex > 0)
            {
                var newIndex = Mathf.Max(currentIndex - _animationStepSize, 0);
                if (_animationPlaybackMode == AnimationPlaybackMode.Chunk)
                    _historyFrameIndex = newIndex;
                else
                    _animationPointIndex = newIndex;

                _isAnimatingExpansion = true;
                _animationPaused = true;
                UpdateAnimationDisplay();
            }
        }

        /// <summary>
        /// Update the display to show points/chunks up to current animation index.
        /// </summary>
        private void UpdateAnimationDisplay()
        {
            if (_animationPlaybackMode == AnimationPlaybackMode.Chunk)
            {
                // Chunk history mode - rebuild visible chunks and ownership from history
                _visibleChunksForAnimation = new HashSet<Vector2Int>();
                _chunkOwnershipAtFrame.Clear();
                _chunkLastEventType.Clear();
                _capitalPositionsAtFrame.Clear();
                _currentCapitalMovement = null;

                for (var i = 0; i < _historyFrameIndex && i < _historyFrames.Count; i++)
                {
                    var frame = _historyFrames[i];

                    if (frame.EventType == HistoryEventType.NewEmpire)
                    {
                        // Track initial capital position when empire spawns
                        _capitalPositionsAtFrame[frame.OwnerEmpireId] = frame.NewCapitalPosition;

                        // Also track as chunk event
                        _visibleChunksForAnimation.Add(frame.ChunkClaimed);
                        _chunkOwnershipAtFrame[frame.ChunkClaimed] = frame.OwnerEmpireId;
                        _chunkLastEventType[frame.ChunkClaimed] = frame.EventType;
                    }
                    else if (frame.EventType == HistoryEventType.CapitalMoved)
                    {
                        // Track capital position changes
                        _capitalPositionsAtFrame[frame.OwnerEmpireId] = frame.NewCapitalPosition;

                        // If this is the last frame being shown, highlight the movement
                        if (i == _historyFrameIndex - 1)
                        {
                            _currentCapitalMovement = (frame.OldCapitalPosition, frame.NewCapitalPosition, frame.OwnerEmpireId);
                        }
                    }
                    else
                    {
                        // Chunk-based events
                        _visibleChunksForAnimation.Add(frame.ChunkClaimed);
                        _chunkOwnershipAtFrame[frame.ChunkClaimed] = frame.OwnerEmpireId;
                        _chunkLastEventType[frame.ChunkClaimed] = frame.EventType;
                    }
                }

                // Show only capitals for empires that have spawned up to this frame
                // (progressive capital rendering instead of all GeneratedPoints at once)
                var visibleCapitals = _capitalPositionsAtFrame.Values.ToList();
                Shared.ReplaceWithRaw(visibleCapitals);

                // Update empire map if toggle is on
                if (_updateEmpireMapDuringAnimation)
                {
                    UpdateEmpireMapForAnimation();
                }

                // Update inspector fields
                _currentAnimationFrame = _historyFrameIndex;
                _lastInspectorFrame = _historyFrameIndex;
                _totalAnimationFrames = _historyFrames.Count;

                if (_historyFrameIndex > 0 && _historyFrameIndex <= _historyFrames.Count)
                {
                    var frame = _historyFrames[_historyFrameIndex - 1];
                    _currentFrameInfo = frame.EventType switch
                    {
                        HistoryEventType.ChunkClaimed => $"{frame.EventType}: Empire {frame.OwnerEmpireId} claimed chunk",
                        HistoryEventType.NewEmpire => $"{frame.EventType}: Empire {frame.OwnerEmpireId} spawned",
                        HistoryEventType.WarConquest => $"{frame.EventType}: Empire {frame.OwnerEmpireId} took from {frame.PreviousOwnerId}",
                        HistoryEventType.Dissolution => $"{frame.EventType}: To Empire {frame.OwnerEmpireId} (was {frame.PreviousOwnerId})",
                        HistoryEventType.EnclaveRemoved => $"{frame.EventType}: To Empire {frame.OwnerEmpireId} (was {frame.PreviousOwnerId})",
                        HistoryEventType.CapitalMoved => $"{frame.EventType}: Empire {frame.OwnerEmpireId} capital moved",
                        _ => ""
                    };
                }
                else
                {
                    _currentFrameInfo = "Start";
                }
            }
            else
            {
                // Tower mode - show points up to current index
                var visibleCount = Mathf.Min(_animationPointIndex, _expansionSequence.Count);
                var visiblePoints = _expansionSequence.Take(visibleCount).ToList();

                // Use ReplaceWithRaw to avoid snapping points away from chunk centers
                Shared.ReplaceWithRaw(visiblePoints);

                // Update inspector fields
                _currentAnimationFrame = _animationPointIndex;
                _lastInspectorFrame = _animationPointIndex;
                _totalAnimationFrames = _expansionSequence.Count;
                _currentFrameInfo = $"Tower {_animationPointIndex}";
            }
        }

        /// <summary>
        /// Get the current animation sequence count for the active mode.
        /// </summary>
        private int GetAnimationMaxCount()
        {
            return _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrames.Count : _expansionSequence.Count;
        }

        /// <summary>
        /// Get the current animation index for the active mode.
        /// </summary>
        private int GetAnimationCurrentIndex()
        {
            return _animationPlaybackMode == AnimationPlaybackMode.Chunk ? _historyFrameIndex : _animationPointIndex;
        }

        /// <summary>
        /// Increment the current animation index for the active mode.
        /// </summary>
        private void IncrementAnimationIndex()
        {
            if (_animationPlaybackMode == AnimationPlaybackMode.Chunk)
                _historyFrameIndex++;
            else
                _animationPointIndex++;
        }

        /// <summary>
        /// Update building visualization in the renderer.
        /// </summary>
        private void UpdateBuildingVisualization()
        {
            var renderer = T_PreviewPointsRenderer.Instance;
            if (renderer != null)
            {
                renderer.SetBuildingPositions(_coverage.ExistingBuildingPositions, ShowBuildings);
            }
        }

        /// <summary>
        /// Update claim visualization in the renderer.
        /// </summary>
        private void UpdateClaimVisualization()
        {
            if (ShowClaims && _coverage.ExistingClaimCount == 0)
            {
                // Auto-detect claims when toggling on
                _coverage.Settings = ActiveCoverageSettings;
                _coverage.AreaBounds = AreaBounds;
                _coverage.DetectExistingClaims();
            }

            var renderer = T_PreviewPointsRenderer.Instance;
            if (renderer != null)
            {
                renderer.SetClaimPositions(_coverage.ExistingClaimPositions, ShowClaims);
            }
        }

        /// <summary>
        /// Detect land chunks in the current area (for coverage mode).
        /// </summary>
        public void DetectCoverageLandChunks()
        {
            _coverage.Settings = ActiveCoverageSettings;
            _coverage.AreaBounds = AreaBounds;
            _coverage.DetectLandChunks();
        }

        /// <summary>
        /// Detect existing buildings in the current area (for coverage mode).
        /// Subscribes to heavy tables (building_state, location_state) on-demand first.
        /// </summary>
        public async void DetectCoverageExistingBuildings()
        {
            await T_WorldControllerConnection.EnsureHeavyTablesSubscribed();
            _coverage.Settings = ActiveCoverageSettings;
            _coverage.AreaBounds = AreaBounds;
            _coverage.DetectExistingBuildings();
            UpdateBuildingVisualization();
        }

        public Vector3[] GetCorners()
        {
            var hx = _rectSize.x * 0.5f;
            var hz = _rectSize.y * 0.5f;

            var cLocal = new[]
            {
                new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, -hz),
            };

            var rot = Quaternion.Euler(0f, AreaYawDeg, 0f);
            for (var i = 0; i < 4; i++)
                cLocal[i] = _rectCenter + rot * cLocal[i];

            return cLocal;
        }

        Vector3[] GetEllipseHandles()
        {
            var hx = _rectSize.x * 0.5f;
            var hz = _rectSize.y * 0.5f;
            var rot = Quaternion.Euler(0f, AreaYawDeg, 0f);

            return new[]
            {
                _rectCenter + rot * new Vector3(-hx, 0, 0), // Left
                _rectCenter + rot * new Vector3(hx, 0, 0), // Right
                _rectCenter + rot * new Vector3(0, 0, hz), // Top
                _rectCenter + rot * new Vector3(0, 0, -hz) // Bottom
            };
        }

        void BeginNewRectangle()
        {
            if (!RayToPlane(out var hit)) return;

            _drag = DragMode.Creating;
            _dragStartWorld = hit;
            _rectStartCenter = hit;
            _rectCenter = hit;
            _rectSize = Vector2.zero;
        }

        void HandleMouse()
        {
            if (!Cam) return;
            var mouseDown = Input.GetMouseButtonDown(0);
            var mouseHeld = Input.GetMouseButton(0);
            var mouseUp = Input.GetMouseButtonUp(0);

            if (Input.GetKey(RotateModifier) && mouseHeld)
            {
                var dx = Input.GetAxis("Mouse X");
                AreaYawDeg += dx * RotateSensitivityDegPerPx * 100f * Time.deltaTime;
                return;
            }

            if (mouseDown)
            {
                if (HitTest(out var mode))
                {
                    _drag = mode;
                    _dragStartWorld = MouseWorldOnPlane();
                    _rectStartCenter = _rectCenter;

                    _scaleCornerIndex = mode switch
                    {
                        DragMode.ScaleNW => 0,
                        DragMode.ScaleNE => 1,
                        DragMode.ScaleSE => 2,
                        DragMode.ScaleSW => 3,
                        _ => -1
                    };

                    if (_scaleCornerIndex >= 0)
                    {
                        var opp = (_scaleCornerIndex + 2) & 3;
                        if (ShapeType == ShapeTypeCode.Rectangle)
                        {
                            var corners = GetCorners();
                            _scaleAnchorWorld = corners[opp];
                        }
                        else
                        {
                            var e = GetEllipseHandles();
                            _scaleAnchorWorld = e[opp];
                        }
                    }
                }
                else
                {
                    BeginNewRectangle();
                }
            }
            else if (mouseHeld && _drag != DragMode.None)
            {
                var now = MouseWorldOnPlane();

                switch (_drag)
                {
                    case DragMode.Creating:
                        {
                            var a = _dragStartWorld; // fixed anchor corner
                            var b = now;

                            var Rot = Quaternion.Euler(0f, AreaYawDeg, 0f);
                            var ex = Rot * Vector3.right;
                            var ez = Rot * Vector3.forward;

                            var ab = b - a;
                            var dx = Vector3.Dot(ab, ex);
                            var dz = Vector3.Dot(ab, ez);
                            var adx = Mathf.Abs(dx);
                            var adz = Mathf.Abs(dz);

                            var uniform = Input.GetKey(UniformScaleModifier);

                            if (uniform)
                            {
                                if (ShapeType == ShapeTypeCode.Rectangle)
                                {
                                    var L = Mathf.Max(0.01f, Mathf.Max(adx, adz));
                                    var sx = Mathf.Sign(dx == 0f ? 1f : dx);
                                    var sz = Mathf.Sign(dz == 0f ? 1f : dz);
                                    var opp = a + ex * (sx * L) + ez * (sz * L);

                                    var center = (a + opp) * 0.5f;
                                    _rectCenter = new Vector3(center.x, PlaneY, center.z);
                                    _rectSize = new Vector2(L, L);
                                }
                                else // circle
                                {
                                    var sx = Mathf.Sign(dx == 0f ? 1f : dx);
                                    var sz = Mathf.Sign(dz == 0f ? 1f : dz);
                                    var S = adx + adz;
                                    var term = Mathf.Sqrt(2f * adx * adz);
                                    var L = Mathf.Max(0.01f, 2f * (S - term));

                                    var opp = a + ex * (sx * L) + ez * (sz * L);
                                    var center = (a + opp) * 0.5f;
                                    _rectCenter = new Vector3(center.x, PlaneY, center.z);
                                    _rectSize = new Vector2(L, L);
                                }
                            }
                            else
                            {
                                var center = a + ex * (dx * 0.5f) + ez * (dz * 0.5f);
                                _rectCenter = new Vector3(center.x, PlaneY, center.z);
                                _rectSize = new Vector2(Mathf.Max(0.01f, adx), Mathf.Max(0.01f, adz));
                            }

                            break;
                        }

                    case DragMode.Moving:
                        {
                            var delta = now - _dragStartWorld;
                            _rectCenter = _rectStartCenter + new Vector3(delta.x, 0f, delta.z);
                            break;
                        }

                    case DragMode.ScaleNW:
                    case DragMode.ScaleNE:
                    case DragMode.ScaleSE:
                    case DragMode.ScaleSW:
                        {
                            var newPtWorld = new Vector3(now.x, PlaneY, now.z);
                            var rotInv = Quaternion.Euler(0f, -AreaYawDeg, 0f);
                            var Rot = Quaternion.Euler(0f, AreaYawDeg, 0f);

                            if (ShapeType == ShapeTypeCode.Rectangle)
                            {
                                if (Input.GetKey(UniformScaleModifier))
                                    newPtWorld = ClampCornerToUniformScale(newPtWorld);

                                var a = rotInv * (_scaleAnchorWorld - _rectCenter);
                                var n = rotInv * (newPtWorld - _rectCenter);

                                var minX = Mathf.Min(a.x, n.x);
                                var maxX = Mathf.Max(a.x, n.x);
                                var minZ = Mathf.Min(a.z, n.z);
                                var maxZ = Mathf.Max(a.z, n.z);

                                var width = Mathf.Max(0.01f, maxX - minX);
                                var height = Mathf.Max(0.01f, maxZ - minZ);
                                var localCenter = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);

                                _rectSize = new Vector2(width, height);
                                _rectCenter = _rectCenter + Rot * localCenter;
                            }
                            else // Ellipse
                            {
                                var n = rotInv * (newPtWorld - _rectCenter);
                                var hx0 = _rectSize.x * 0.5f;
                                var hz0 = _rectSize.y * 0.5f;
                                var hx = hx0;
                                var hz = hz0;

                                if (_scaleCornerIndex is 0 or 1)
                                    hx = Mathf.Max(0.01f, (Mathf.Abs(n.x) + hx0) / 2f);
                                if (_scaleCornerIndex is 2 or 3)
                                    hz = Mathf.Max(0.01f, (Mathf.Abs(n.z) + hz0) / 2f);

                                if (Input.GetKey(UniformScaleModifier))
                                {
                                    if (_scaleCornerIndex is 0 or 1) hz = hx;
                                    else hx = hz;
                                }

                                if (!EllipseOppositeHandleAnchored)
                                {
                                    _rectSize = new Vector2(hx * 2f, hz * 2f);
                                }
                                else
                                {
                                    var ex = Rot * Vector3.right;
                                    var ez = Rot * Vector3.forward;

                                    var C = _rectCenter;
                                    var Cprime = C;

                                    switch (_scaleCornerIndex)
                                    {
                                        case 1:
                                            {
                                                var L = C + (-ex * hx0);
                                                Cprime = L + ex * hx;
                                                break;
                                            } // keep left
                                        case 0:
                                            {
                                                var R = C + (ex * hx0);
                                                Cprime = R - ex * hx;
                                                break;
                                            } // keep right
                                        case 2:
                                            {
                                                var B = C + (-ez * hz0);
                                                Cprime = B + ez * hz;
                                                break;
                                            } // keep bottom
                                        case 3:
                                            {
                                                var T = C + (ez * hz0);
                                                Cprime = T - ez * hz;
                                                break;
                                            } // keep top
                                    }

                                    _rectCenter = Cprime;
                                    _rectSize = new Vector2(hx * 2f, hz * 2f);
                                }
                            }

                            break;
                        }
                }
            }
            else if (mouseUp)
            {
                _drag = DragMode.None;
                _scaleCornerIndex = -1;
            }
        }

        bool HitTest(out DragMode mode)
        {
            mode = DragMode.None;
            var m = MouseWorldOnPlane();

            // helper to compute world-space handle radius
            float HR(Vector3 p)
            {
                var r = T_ToolCommon.GetHandleRadiusWorldAt(
                    p,
                    Cam,
                    UseScreenSpaceHandles,
                    HandleWorldRadius,
                    HandleScreenRadiusPixels,
                    HandlePixelSpaceCompensation,
                    HandlePixelRadiusCompMultiplier,
                    HandleRadiusWorldClamp,
                    T_ToolCommon.GetScaleCompensation(ScaleCompensateRoot)
                );
                return r * 1.75f;
            }

            if (ShapeType == ShapeTypeCode.Rectangle)
            {
                var c = GetCorners();

                var r0 = HR(c[0]);
                if ((m - c[0]).sqrMagnitude <= r0 * r0)
                {
                    mode = DragMode.ScaleNW;
                    return true;
                }

                var r1 = HR(c[1]);
                if ((m - c[1]).sqrMagnitude <= r1 * r1)
                {
                    mode = DragMode.ScaleNE;
                    return true;
                }

                var r2 = HR(c[2]);
                if ((m - c[2]).sqrMagnitude <= r2 * r2)
                {
                    mode = DragMode.ScaleSE;
                    return true;
                }

                var r3 = HR(c[3]);
                if ((m - c[3]).sqrMagnitude <= r3 * r3)
                {
                    mode = DragMode.ScaleSW;
                    return true;
                }

                if (PointInShape(m))
                {
                    mode = DragMode.Moving;
                    return true;
                }

                return false;
            }
            else
            {
                var h = GetEllipseHandles();

                var r0 = HR(h[0]);
                if ((m - h[0]).sqrMagnitude <= r0 * r0)
                {
                    mode = DragMode.ScaleNW;
                    return true;
                }

                var r1 = HR(h[1]);
                if ((m - h[1]).sqrMagnitude <= r1 * r1)
                {
                    mode = DragMode.ScaleNE;
                    return true;
                }

                var r2 = HR(h[2]);
                if ((m - h[2]).sqrMagnitude <= r2 * r2)
                {
                    mode = DragMode.ScaleSE;
                    return true;
                }

                var r3 = HR(h[3]);
                if ((m - h[3]).sqrMagnitude <= r3 * r3)
                {
                    mode = DragMode.ScaleSW;
                    return true;
                }

                if (PointInShape(m))
                {
                    mode = DragMode.Moving;
                    return true;
                }

                return false;
            }
        }


        bool RayToPlane(out Vector3 world)
        {
            world = default;
            if (Cam == null) return false;
            var ray = Cam.ScreenPointToRay(Input.mousePosition);
            if (_plane.Raycast(ray, out var dist))
            {
                world = ray.GetPoint(dist);
                return true;
            }

            return false;
        }

        Vector3 MouseWorldOnPlane()
        {
            RayToPlane(out var w);
            return w;
        }

        void UpdateBounds()
        {
            var c = GetCorners();
            AreaBounds = ComputeAABBOfCorners(c);
        }

        void DrawAreaFill(Vector3[] c)
        {
            Gizmos.DrawLine(c[0], c[1]);
            Gizmos.DrawLine(c[1], c[2]);
            Gizmos.DrawLine(c[2], c[3]);
            Gizmos.DrawLine(c[3], c[0]);
        }

        void ResetArea()
        {
            _rectCenter = new Vector3(0, PlaneY, 0);
            _rectSize = new Vector2(50, 50);
            UpdateBounds();
        }

        bool PointInShape(Vector3 world)
        {
            var rotInv = Quaternion.Euler(0f, -AreaYawDeg, 0f);
            var p = rotInv * (world - _rectCenter);
            var hx = _rectSize.x * 0.5f;
            var hz = _rectSize.y * 0.5f;

            if (ShapeType == ShapeTypeCode.Rectangle)
                return Mathf.Abs(p.x) <= hx && Mathf.Abs(p.z) <= hz;

            var nx = p.x / Mathf.Max(1e-5f, hx);
            var nz = p.z / Mathf.Max(1e-5f, hz);
            return (nx * nx + nz * nz) <= 1f;
        }

        Vector3 ClampCornerToUniformScale(Vector3 mouseWorld)
        {
            var rot = Quaternion.Euler(0f, AreaYawDeg, 0f);
            var rotInv = Quaternion.Euler(0f, -AreaYawDeg, 0f);

            var anchorW = _scaleAnchorWorld;
            var v = rotInv * (mouseWorld - anchorW);

            var s = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.z));
            if (s < 0.01f) s = 0.01f;

            var vx = Mathf.Sign(v.x == 0f ? 1f : v.x) * s;
            var vz = Mathf.Sign(v.z == 0f ? 1f : v.z) * s;

            return anchorW + rot * new Vector3(vx, 0f, vz);
        }

        Bounds ComputeAABBOfCorners(Vector3[] c)
        {
            var min = new Vector3(Mathf.Min(Mathf.Min(c[0].x, c[1].x), Mathf.Min(c[2].x, c[3].x)), PlaneY,
                Mathf.Min(Mathf.Min(c[0].z, c[1].z), Mathf.Min(c[2].z, c[3].z)));
            var max = new Vector3(Mathf.Max(Mathf.Max(c[0].x, c[1].x), Mathf.Max(c[2].x, c[3].x)), PlaneY,
                Mathf.Max(Mathf.Max(c[0].z, c[1].z), Mathf.Max(c[2].z, c[3].z)));
            var size = max - min;
            size.y = 0.01f;
            return new Bounds((min + max) * 0.5f, size);
        }

        public static event Action<CountMode, CountMode> OnPlacementCountModeUpdated;
        public void SetPlacementCountMode(CountMode value)
        {
            var prevValue = PlacementCountMode;
            PlacementCountMode = value;

            GeneratePreview();
            OnPlacementCountModeUpdated?.Invoke(prevValue, PlacementCountMode);
        }

        public static event Action<int, int> OnPlacementCountUpdated;
        public void SetPlacementAmount(int value)
        {
            var prevValue = 0;

            switch (PlacementCountMode)
            {
                case CountMode.ByDensity:
                    {
                        prevValue = (int)DensityPerKm2;
                        DensityPerKm2 = value;
                        break;
                    }
                case CountMode.FixedTotal:
                    {
                        prevValue = FixedTotalCount;
                        FixedTotalCount = value;
                        break;
                    }
            }

            GeneratePreview();
            OnPlacementCountUpdated?.Invoke(prevValue, value);
        }

        public void SetLocalNoise(bool isOn)
        {
            UseLocalPositionsForNoise = isOn;
            GeneratePreview();
        }

        public void SetStrictCount(bool isOn)
        {
            StrictCount = isOn;
            GeneratePreview();
        }

        /// <summary>
        /// Update the game's empire renderer with generated empire data.
        /// Called manually (not on every preview update) to avoid memory issues.
        /// </summary>
        private bool _isUpdatingEmpireRenderer = false;
        public async void UpdateGameEmpireRenderer()
        {
            // Prevent concurrent calls
            if (_isUpdatingEmpireRenderer)
            {
                Debug.LogWarning("[T_NoiseAreaTool] Empire renderer update already in progress");
                return;
            }

            var renderer = GlobalWorldMapRenderer.Instance;
            if (renderer == null)
            {
                Debug.LogWarning("[T_NoiseAreaTool] GlobalWorldMapRenderer not available");
                return;
            }

            // Empty tree: hide the empire map and return
            if (_coverage?.EmpireTree == null || _coverage.EmpireTree.AllNodes.Count == 0)
            {
                if (renderer.EmpireRend_Data != null)
                    renderer.EmpireRend_Data.enabled = false;
                return;
            }

            _isUpdatingEmpireRenderer = true;
            try
            {
                // Generate empire map data from our empire tree
                // Uses same megaHexesPerChunk as terrain map for matching scale
                var empireMapData = _coverage.GenerateGlobalEmpireMapData();
                if (empireMapData == null)
                {
                    Debug.LogWarning("[T_NoiseAreaTool] Failed to generate empire map data");
                    return;
                }

                // Only pass the tool connection when showing real DB empires; generated coverage
                // uses sequential IDs that don't exist in the DB, so null lets the hash fallback run.
                var globalConn = _showingExistingEmpires ? T_WorldControllerConnection.GlobalConnection : null;
                var changed = await renderer.UpdateEmpireMapData(empireMapData, globalConn);
                Debug.Log($"[T_NoiseAreaTool] Updated game empire renderer, changed={changed}");

                // Ensure the empire renderer is visible
                if (renderer.EmpireRend_Data != null)
                {
                    renderer.EmpireRend_Data.enabled = true;
                    ApplyEmpireMapOpacity(renderer);
                }
            }
            finally
            {
                _isUpdatingEmpireRenderer = false;
            }
        }

        /// <summary>
        /// Apply the current _empireMapFillOpacity to the empire map renderer.
        /// </summary>
        private void ApplyEmpireMapOpacity(GlobalWorldMapRenderer renderer)
        {
            if (renderer.EmpireRend_Data == null) return;
            var propBlock = new MaterialPropertyBlock();
            renderer.EmpireRend_Data.GetPropertyBlock(propBlock);
            propBlock.SetFloat(FillOpacity, _empireMapFillOpacity);
            renderer.EmpireRend_Data.SetPropertyBlock(propBlock);
        }

        /// <summary>
        /// Look up the actual empire color from the DB emblem data. Falls back to a
        /// deterministic hash color if emblem/color data is unavailable.
        /// </summary>
        private static Color GetEmpireColorFromDb(Global.DbConnection conn, ulong empireEntityId)
        {
            var emblem = conn.Db.EmpireEmblemState.EntityId.Find(empireEntityId);
            if (emblem != null)
            {
                var colorDesc = conn.Db.EmpireColorDesc.Id.Find(emblem.Color1Id);
                if (colorDesc != null)
                    return colorDesc.ColorArgb.ToColorARGB();
            }

            // Fallback: deterministic hash color
            var hash = empireEntityId * 2654435761ul;
            return Color.HSVToRGB(
                (float)((hash % 360ul) / 360.0),
                0.6f + ((hash >> 10) % 40) / 100f,
                0.7f + ((hash >> 20) % 30) / 100f);
        }

        /// <summary>
        /// Load existing empire data from the global DB and push it through the same
        /// visualization pipeline as the coverage algorithm (yellow dots, empire gizmos,
        /// map fill). Caches the current generated data so it can be restored.
        /// </summary>
        public void ShowExistingEmpires()
        {
            var globalConn = T_WorldControllerConnection.GlobalConnection;
            if (globalConn == null)
            {
                Debug.LogWarning("[ShowExistingEmpires] No global connection, cannot read empire data");
                return;
            }

            // --- Cache the current generated data before overwriting ---
            _cachedGeneratedTree = _coverage.EmpireTree;
            _cachedGeneratedPoints = new List<Vector3>(_coverage.GeneratedPoints);
            _cachedGeneratedChunks = new List<Vector2Int>(_coverage.GeneratedChunks);

            var tree = new EmpireExpansionTree();
            _dbTowerColors.Clear();
            var nodeId = 0;

            // --- Pass 1a: Build one tree node per watchtower from EmpireNodeState ---
            var watchtowerNodes = new Dictionary<ulong, EmpireExpansionTree.Node>();
            var empireColors = new Dictionary<ulong, Color>();
            var towerCountPerEmpire = new Dictionary<ulong, int>();
            // Track per-empire tower index for each node so we can assign colors after counting
            var nodeTowerIndex = new Dictionary<int, int>();

            foreach (var ens in globalConn.Db.EmpireNodeState.Iter())
            {
                // Empire color from DB emblem, with hash fallback
                if (!empireColors.TryGetValue(ens.EmpireEntityId, out var empireColor))
                {
                    empireColor = GetEmpireColorFromDb(globalConn, ens.EmpireEntityId);
                    empireColors[ens.EmpireEntityId] = empireColor;
                    towerCountPerEmpire[ens.EmpireEntityId] = 0;
                }

                var towerIdx = towerCountPerEmpire[ens.EmpireEntityId]++;

                SmallHexTile tile = ens.Location;
                var node = new EmpireExpansionTree.Node
                {
                    Id = nodeId,
                    EmpireEntityId = ens.EmpireEntityId,
                    WatchtowerEntityId = ens.EntityId,
                    Chunk = new Vector2Int(tile.ChunkCoordinates.X, tile.ChunkCoordinates.Z),
                    WorldPosition = tile.ToCenterPosition(),
                    Color = empireColor, // Empire color for map fill + chunk squares
                };

                watchtowerNodes[ens.EntityId] = node;
                nodeTowerIndex[nodeId] = towerIdx;
                tree.MotherNodes.Add(node);
                tree.AllNodes.Add(node);
                nodeId++;
            }

            // --- Pass 1b: Assign per-tower colors using golden-ratio hue distribution ---
            // Use high saturation/value so hue differences are clearly visible,
            // regardless of how desaturated the empire base color might be.
            foreach (var node in tree.AllNodes)
            {
                var empireColor = empireColors[node.EmpireEntityId];
                var towerIdx = nodeTowerIndex[node.Id];

                Color.RGBToHSV(empireColor, out var h, out _, out _);
                // Golden-ratio offset gives maximally distinct hues; fixed s/v ensures vivid colors
                var towerColor = Color.HSVToRGB((h + towerIdx * 0.618033988749895f) % 1f, 0.8f, 0.9f);
                _dbTowerColors[node.Id] = towerColor;
            }

            if (watchtowerNodes.Count == 0)
            {
                Debug.LogWarning("[ShowExistingEmpires] No watchtower data found in the database");
                // Still activate the mode with an empty tree so the map clears
                _coverage.SetEmpireTreeFromExternal(tree, new List<Vector3>(), new List<Vector2Int>());
                _isAnimatingExpansion = false;
                _animationPaused = false;
                _showingExistingEmpires = true;
                Shared.ReplaceWithRaw(new List<Vector3>());
                UpdateGameEmpireRenderer();
                return;
            }

            // --- Pass 2: Assign chunks to watchtower nodes via WatchtowerEntityId ---
            var allChunks = new HashSet<Vector2Int>();
            foreach (var ecs in globalConn.Db.EmpireChunkState.Iter())
            {
                if (!watchtowerNodes.TryGetValue(ecs.WatchtowerEntityId, out var node)) continue;

                var coord = TerrainChunkState.ChunkCoordinatesFromChunkIndex(ecs.ChunkIndex);
                var chunk = new Vector2Int(coord.X, coord.Z);

                node.OwnedChunks.Add(chunk);
                node.UpdateBoundsForChunk(chunk);
                tree.ChunkToEmpire[chunk] = node;
                allChunks.Add(chunk);
            }

            // --- Ensure terrain + chunk size are initialized ---
            _coverage.EnsureTerrainDataCached();
            _coverage.EnsureChunkWorldSize(allChunks);

            // --- Build points + chunks lists (one per watchtower) ---
            var points = new List<Vector3>();
            var chunks = new List<Vector2Int>();
            foreach (var node in tree.AllNodes)
            {
                points.Add(node.WorldPosition);
                chunks.Add(node.Chunk);
            }

            // --- Push into CoverageDistribution and update visuals ---
            _coverage.SetEmpireTreeFromExternal(tree, points, chunks);

            _isAnimatingExpansion = false;
            _animationPaused = false;
            _showingExistingEmpires = true;

            Shared.ReplaceWithRaw(_coverage.GeneratedPoints);
            UpdateGameEmpireRenderer();

            // log empire colors
            foreach (var kvp in empireColors)
            {
                var empire = globalConn.Db.EmpireState.EntityId.Find(kvp.Key);
                var name = empire?.Name ?? "Unknown";
                Debug.Log($"[ShowExistingEmpires]   Empire '{name}' (id={kvp.Key}, type={empire?.OwnerType})");
            }
        }

        /// <summary>
        /// Restore previously generated coverage data after toggling off "Show Existing Empires".
        /// </summary>
        public void RestoreGeneratedCoverageIfNeeded()
        {
            _showingExistingEmpires = false;
            _dbTowerColors.Clear();

            if (_cachedGeneratedTree != null)
            {
                _coverage.SetEmpireTreeFromExternal(
                    _cachedGeneratedTree,
                    _cachedGeneratedPoints,
                    _cachedGeneratedChunks);

                Shared.ReplaceWithRaw(_coverage.GeneratedPoints);
                UpdateGameEmpireRenderer();
            }
            else
            {
                // No prior generated data: clear all visualizations
                _coverage.SetEmpireTreeFromExternal(
                    new EmpireExpansionTree(),
                    new List<Vector3>(),
                    new List<Vector2Int>());
                Shared.ReplaceWithRaw(new List<Vector3>());
                UpdateGameEmpireRenderer();
            }

            _cachedGeneratedTree = null;
            _cachedGeneratedPoints = null;
            _cachedGeneratedChunks = null;
        }

        /// <summary>
        /// Clear "Show Existing Empires" state and reset the UI toggle.
        /// Called after clearing NPC watchtowers to avoid showing stale data.
        /// </summary>
        public void ClearShowExistingEmpires()
        {
            if (!_showingExistingEmpires) return;
            RestoreGeneratedCoverageIfNeeded();
            OnCoverageRegenerated?.Invoke();
        }

        /// <summary>
        /// Update the empire map to reflect the current animation state.
        /// Temporarily modifies ChunkToEmpire to match animation ownership.
        /// </summary>
        private async void UpdateEmpireMapForAnimation()
        {
            if (_isUpdatingEmpireRenderer || _coverage?.EmpireTree == null) return;

            var renderer = GlobalWorldMapRenderer.Instance;
            if (renderer == null) return;

            _isUpdatingEmpireRenderer = true;
            try
            {
                var tree = _coverage.EmpireTree;

                // Build empire ID -> Node lookup
                var idToNode = new Dictionary<int, EmpireExpansionTree.Node>();
                foreach (var node in tree.AllNodes)
                {
                    idToNode[node.Id] = node;
                }

                // Save original ChunkToEmpire and OwnedChunks
                var originalChunkToEmpire = new Dictionary<Vector2Int, EmpireExpansionTree.Node>(tree.ChunkToEmpire);
                var originalOwnedChunks = new Dictionary<EmpireExpansionTree.Node, HashSet<Vector2Int>>();
                foreach (var node in tree.AllNodes)
                {
                    originalOwnedChunks[node] = new HashSet<Vector2Int>(node.OwnedChunks);
                }

                // Temporarily modify tree to match animation state
                tree.ChunkToEmpire.Clear();
                foreach (var node in tree.AllNodes)
                {
                    node.OwnedChunks.Clear();
                }

                foreach (var kvp in _chunkOwnershipAtFrame)
                {
                    var chunk = kvp.Key;
                    var ownerId = kvp.Value;
                    if (idToNode.TryGetValue(ownerId, out var ownerNode))
                    {
                        tree.ChunkToEmpire[chunk] = ownerNode;
                        ownerNode.OwnedChunks.Add(chunk);
                    }
                }

                // Generate empire map from modified tree
                var empireMapData = _coverage.GenerateGlobalEmpireMapData();

                // Restore original state immediately
                tree.ChunkToEmpire.Clear();
                foreach (var kvp in originalChunkToEmpire)
                {
                    tree.ChunkToEmpire[kvp.Key] = kvp.Value;
                }
                foreach (var node in tree.AllNodes)
                {
                    node.OwnedChunks.Clear();
                    if (originalOwnedChunks.TryGetValue(node, out var chunks))
                    {
                        foreach (var c in chunks)
                        {
                            node.OwnedChunks.Add(c);
                        }
                    }
                }

                if (empireMapData != null)
                {
                    await renderer.UpdateEmpireMapData(empireMapData);

                    if (renderer.EmpireRend_Data != null)
                        ApplyEmpireMapOpacity(renderer);
                }
            }
            finally
            {
                _isUpdatingEmpireRenderer = false;
            }
        }

        public void RefreshPoints()
        {
            GeneratePreview();
        }
    }
}