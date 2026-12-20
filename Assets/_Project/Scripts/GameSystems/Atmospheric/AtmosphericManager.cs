using System;
using UnityEngine;
using System.Collections.Generic;
using BitCraft.Spacetime;
using Unity.Collections;
using Unity.Jobs;
using System.Linq;
using Unity.Burst;
using BitCraft;
using BitCraft.VFX;
using Random = UnityEngine.Random;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class AtmosphericManager : MonoBehaviour
{
    private const float DefaultBiomeTransitionDuration = 1.5f;

    [GenerateTestsForBurstCompatibility, BurstCompile]
    internal struct CellState
    {
        public HexCoordinates Coordinates;
        public Vector3 Position;
        public int Density;         // u8|u8|u8|u8
        public uint Biomes;         // u8|u8|u8|u8
        public int VfxIndex;
        public int VfxHashcode;
        public float VfxNextUpdate;

        public CellState(HexCoordinates coordinates, Vector3 position, uint biomes, int density, float delay)
        {
            Coordinates = coordinates;
            Position = position;
            Density = density;
            Biomes = biomes;
            VfxIndex = 0;
            VfxHashcode = 0;
            VfxNextUpdate = Time.realtimeSinceStartup + delay;
        }
    }

    [GenerateTestsForBurstCompatibility, BurstCompile]
    internal struct JobVfxSettings
    {
        public int index;
        public int biome;
        public float density;
        public Vector2 despawnTime;
    }

    [GenerateTestsForBurstCompatibility, BurstCompile]
    internal struct VfxInstance
    {
        public long cellHash;
        public int index;
        public int biome;
    }

    struct VfxState
    {
        public string vfxId;
        public BitCraft.VFX.VfxInstance vfx;
    }

    private NativeHashMap<long, CellState> _cells;
    private Dictionary<int, VfxState> _spawnedVfx = new Dictionary<int, VfxState>(); // gameobject hashcode, vfx data
    private NativeArray<float> _jobOutput; // (startBiome1, startBiome2, startBiomeBlendPct, endBiome1, endBiome2, endBiomeBlendPct, globalBlendPct)
    private NativeList<VfxInstance> _generatedVfx;
    private NativeList<long> _disposedVfx; // cell hash
    private NativeArray<JobVfxSettings> _vfxSettings;
    private NativeArray<Vector3Int> _fogDrawDistance; // in large tiles, start, max calculation, max draw

    public static AtmosphericManager Shared { get; private set; }

    [SerializeField, Tooltip("Percentage of the draw distance used to calculate fog biome blending"), Range(0f, 1f)]
    private float _fogCalculationRadius = 0.5f;

    [SerializeField, Tooltip("Percentage of the draw distance in which vfx can spawn"), Range(0f, 1f)]
    private float _vfxRadius = 0.5f;

    [SerializeField, Tooltip("Time in seconds to blend atmospheric values when biome influence changes"), Min(0.01f)]
    private float _biomeTransitionDuration = DefaultBiomeTransitionDuration;

    public int VfxRadius => Mathf.CeilToInt(UserPrefs.EntityRadius * _vfxRadius);
    private int FogCalculationRadius => Mathf.CeilToInt(UserPrefs.EntityRadius * _fogCalculationRadius);


    [SerializeField, Tooltip("Min/Max time between each spawn attempt")]
    private Vector2 _spawnDelay = new Vector2(5f, 10f);

    // Atmospheric Height Fog (BOXOPHOBIC, Asset Store). Without it (BITCRAFT_HEIGHTFOG undefined) there is no
    // height fog, but the directional light colour it carried is still computed and published to shaders.
#if BITCRAFT_HEIGHTFOG
    [SerializeField]
    private AtmosphericHeightFog.HeightFogGlobal _heightFogGlobal;
#endif
    private Color _directionalColor = Color.white;

    [SerializeField]
    private DayNightCycle _dayNightCycle;

    [SerializeField]
    private GameObject _cloudPlane;
    [SerializeField]
    private float _cloudHeight = 1000f;

    private float playerCameraDistanceNormalized;
    private Transform playerTransform => Player.Local.transform;
    public float playerDistanceOffsetMultiplierStart = 1f;
    public float playerDistanceOffsetMultiplierEnd = 1f;


    private int _biomesCount;

    [SerializeField, Tooltip("Reduce starting fog based on the quality settings")]
    private float[] _startFogPctByQualitySettings;
    [SerializeField, Tooltip("Sets default fog calculation radius based on the quality settings")]
    private float[] _calculationRadiusByQualitySettings;
    [SerializeField, Tooltip("Fog density based on the quality settings")]
    private float[] _densityByQualitySettings;

    public Volume GlobalPostProcessingVolume;

    // NativeHashMap into NativeArray is several orders of manitude faster than NativeHashSet for iterration, so use a hashmap (terrain hash => true)
    // Note: this isn't used by the atmospheric manager itself, but is required to keep track of the new and deleted tiles
    private NativeHashMap<long, int> _knownTiles;

    private HexCoordinates _lastHexCoordinates;

    private int _cachedResolution;

#if UNITY_EDITOR
    [System.Serializable]
    class DebugStats
    {
        public float ms;
        public Biome biomeStart1;
        public Biome biomeStart2;
        public float biomeStartBlend;
        public Biome biomeEnd1;
        public Biome biomeEnd2;
        public float biomeEndBlend;
        public float globalBlend;
    }

    [Header("Debug")]

    [SerializeField]
    private DebugStats _debugStats;
#endif

    private Vector2 _cachedSpawnDelay;
    private float _cachedVfxRadius;
    private float _cachedFogCalculationRadius;
    private SmoothedFogState _smoothedFogState;
    private bool _fogStateInitialized;
    private Texture2D _fromColorRamp;
    private Texture2D _fromColorRampSecondary;
    private float _fromColorRampBlend;
    private Texture2D _toColorRamp;
    private Texture2D _toColorRampSecondary;
    private float _toColorRampBlend;
    private float _colorRampTransitionPct;
    private bool _colorRampStateInitialized;

    private struct SmoothedFogState
    {
        public float FogIntensity;
        public float FogDistanceStart;
        public float FogDistanceEnd;
        public float FogHeightStart;
        public float FogHeightEnd;
        public float DirectionalIntensity;
        public Color DirectionalColor;
        public float SkyboxFogIntensity;
        public float NoiseIntensity;
    }



    private void Awake()
    {
        if (_biomeTransitionDuration <= 0f)
        {
            _biomeTransitionDuration = DefaultBiomeTransitionDuration;
        }

        Shared = this;
        _biomesCount = System.Enum.GetNames(typeof(Biome)).Length;
        enabled = false;
        PlayerSignInHandler.SignedIn += () => enabled = true;
        UserPrefs.Brightness.ValueChanged += OnBrightnessValueChanged;
        SetBrightnessValue(UserPrefs.Brightness);
        ParticleEffects.CategoryToggled += OnParticleCategoryToggled;
        UserPrefs.DisableAtmosphericFog.ValueChanged += OnDisableAtmosphericFogChanged;
        SetAtmosphericFogDisabled(UserPrefs.DisableAtmosphericFog);
    }

    private void OnDisableAtmosphericFogChanged(bool disabled) => SetAtmosphericFogDisabled(disabled);

    private void SetAtmosphericFogDisabled(bool disabled)
    {
#if BITCRAFT_HEIGHTFOG
        if (_heightFogGlobal == null)
        {
            return;
        }

        // Keep HeightFogGlobal running across logins so shader globals (including color ramps and
        // nonzero distance/height/noise divisors) are initialized and refreshed even with fog hidden.
        // Zero intensity alone cannot suppress NaNs calculated from uninitialized shader globals.
        _heightFogGlobal.fogIntensity = disabled ? 0f : _smoothedFogState.FogIntensity;
        if (disabled)
        {
            Shader.SetGlobalFloat("AHF_FogIntensity", 0f);
        }
#endif
    }

    private void OnParticleCategoryToggled(ParticleCategory category, bool disabled)
    {
        if (category != ParticleCategory.Biomes || !disabled || !_cells.IsCreated)
        {
            return;
        }

        var cellHashes = _cells.GetKeyArray(Allocator.Temp);
        foreach (var cellHash in cellHashes)
        {
            DespawnVfx(cellHash);
        }
        cellHashes.Dispose();
    }

    private void SetBrightnessValue(float value)
    {
        var baseExposure = 0.2f; // default or base value already set in the volume
        if (GlobalPostProcessingVolume.profile.TryGet<ColorAdjustments>(out var colorAdjustment))
        {
            colorAdjustment.postExposure.value = baseExposure + (value - 0.5f) * 1.5f;
        }
    }

    private void OnBrightnessValueChanged(float value)
    {
        SetBrightnessValue(value);
    }

    private void OnEnable()
    {
        CameraController.Instance.OnMap += OnMapToggled;
    }

    private void OnDisable()
    {
        CameraController.Instance.OnMap -= OnMapToggled;
    }

    private void OnMapToggled(bool value)
    {
        RenderSettings.fog = !value;
        CameraController.Instance.Camera.clearFlags = !value ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
    }

    public void Init()
    {
        bool modifiedCalculationRadius = _cachedFogCalculationRadius != 0f && _fogCalculationRadius != _cachedFogCalculationRadius;

        _cachedResolution = UserPrefs.Quality;

        var largeTileCount = HexCoordinates.CoordinatesInRadius(new HexCoordinates(), Mathf.Max(VfxRadius, FogCalculationRadius)).Count() + 1;

        if (_knownTiles.IsCreated)
        {
            DisposeNativeArrays();
        }

        _knownTiles = new NativeHashMap<long, int>(largeTileCount, Allocator.Persistent);
        _cells = new NativeHashMap<long, CellState>(largeTileCount, Allocator.Persistent);
        _jobOutput = new NativeArray<float>(7, Allocator.Persistent);
        _generatedVfx = new NativeList<VfxInstance>(largeTileCount, Allocator.Persistent);
        _disposedVfx = new NativeList<long>(largeTileCount, Allocator.Persistent);
        _fogDrawDistance = new NativeArray<Vector3Int>(_biomesCount, Allocator.Persistent);    // min calculation+display, max calculation, max display

        var vfxSettingsList = new List<JobVfxSettings>();
        var resolutionPercentage = _startFogPctByQualitySettings[_cachedResolution];

        if (!modifiedCalculationRadius)
        {
            _fogCalculationRadius = _calculationRadiusByQualitySettings[_cachedResolution];
        }

        float entityRadius = UserPrefs.EntityRadius;
        for (int i = 0; i < _biomesCount; i++)
        {
            var startDistance = Mathf.CeilToInt(MainSceneController.Shared.HexTerrainData.LayersData[i].Fog.startFogDistance * resolutionPercentage);

            // Integrate PlayerRatio directly into the startDistance calculation
            startDistance = Mathf.CeilToInt(startDistance * (1 + playerCameraDistanceNormalized));

            // draw distance is [startFogDistance, endFogRatio * draw distance (or startFogDistance + 1 if endFogRatio * draw distance is smaller)]
            _fogDrawDistance[i] = new Vector3Int(
                // Min Distance
                startDistance,
                // Max Calculation Distance
                Mathf.Max(startDistance + 1, Mathf.CeilToInt(_fogCalculationRadius * entityRadius)),
                // Max Draw Distance
                Mathf.Max(startDistance + 1, Mathf.CeilToInt(MainSceneController.Shared.HexTerrainData.LayersData[i].Fog.endFogRatio * entityRadius))
            );


            for (int j = 0; j < MainSceneController.Shared.HexTerrainData.LayersData[i].Vfx.Length; j++)
            {
                var settings = MainSceneController.Shared.HexTerrainData.LayersData[i].Vfx[j];
                vfxSettingsList.Add(new JobVfxSettings { biome = i, index = j, density = settings.density, despawnTime = settings.despawnTime });
            }
        }
        _vfxSettings = new NativeArray<JobVfxSettings>(vfxSettingsList.Count, Allocator.Persistent);
        for (int i = 0; i < _vfxSettings.Length; i++)
        {
            _vfxSettings[i] = vfxSettingsList[i];
        }

        _lastHexCoordinates = new HexCoordinates();
        _cachedSpawnDelay = _spawnDelay;
        _cachedVfxRadius = _vfxRadius;
        _cachedFogCalculationRadius = _fogCalculationRadius;
        _fogStateInitialized = false;
        _colorRampStateInitialized = false;

        UpdateVisibility();
    }

    void DisposeNativeArrays()
    {
        if (_knownTiles.IsCreated)
        {
            _knownTiles.Dispose();
            _cells.Dispose();
            _jobOutput.Dispose();
            _generatedVfx.Dispose();
            _disposedVfx.Dispose();
            _vfxSettings.Dispose();
            _fogDrawDistance.Dispose();
        }
    }

    private void OnDestroy()
    {
        ParticleEffects.CategoryToggled -= OnParticleCategoryToggled;
        UserPrefs.DisableAtmosphericFog.ValueChanged -= OnDisableAtmosphericFogChanged;
        DisposeNativeArrays();
    }

    private float GetFogTransitionStep()
    {
        var deltaTime = Mathf.Max(0f, Time.deltaTime);
        if (deltaTime <= 0f)
        {
            return 0f;
        }

        var transitionDuration = Mathf.Max(0.01f, _biomeTransitionDuration);
        return Mathf.Clamp01(deltaTime / transitionDuration);
    }

    private void ApplyFogState(
        float fogIntensity,
        float fogDistanceStart,
        float fogDistanceEnd,
        float fogHeightStart,
        float fogHeightEnd,
        float directionalIntensity,
        Color directionalColor,
        float skyboxFogIntensity,
        float noiseIntensity,
        bool forceUpdate)
    {
        if (!_fogStateInitialized || forceUpdate)
        {
            _smoothedFogState = new SmoothedFogState
            {
                FogIntensity = fogIntensity,
                FogDistanceStart = fogDistanceStart,
                FogDistanceEnd = fogDistanceEnd,
                FogHeightStart = fogHeightStart,
                FogHeightEnd = fogHeightEnd,
                DirectionalIntensity = directionalIntensity,
                DirectionalColor = directionalColor,
                SkyboxFogIntensity = skyboxFogIntensity,
                NoiseIntensity = noiseIntensity
            };
            _fogStateInitialized = true;
        }
        else
        {
            var step = GetFogTransitionStep();

            _smoothedFogState.FogIntensity = Mathf.Lerp(_smoothedFogState.FogIntensity, fogIntensity, step);
            _smoothedFogState.FogDistanceStart = Mathf.Lerp(_smoothedFogState.FogDistanceStart, fogDistanceStart, step);
            _smoothedFogState.FogDistanceEnd = Mathf.Lerp(_smoothedFogState.FogDistanceEnd, fogDistanceEnd, step);
            _smoothedFogState.FogHeightStart = Mathf.Lerp(_smoothedFogState.FogHeightStart, fogHeightStart, step);
            _smoothedFogState.FogHeightEnd = Mathf.Lerp(_smoothedFogState.FogHeightEnd, fogHeightEnd, step);
            _smoothedFogState.DirectionalIntensity = Mathf.Lerp(_smoothedFogState.DirectionalIntensity, directionalIntensity, step);
            _smoothedFogState.DirectionalColor = Color.Lerp(_smoothedFogState.DirectionalColor, directionalColor, step);
            _smoothedFogState.SkyboxFogIntensity = Mathf.Lerp(_smoothedFogState.SkyboxFogIntensity, skyboxFogIntensity, step);
            _smoothedFogState.NoiseIntensity = Mathf.Lerp(_smoothedFogState.NoiseIntensity, noiseIntensity, step);
        }

        _directionalColor = _smoothedFogState.DirectionalColor;
#if BITCRAFT_HEIGHTFOG
        _heightFogGlobal.fogIntensity = UserPrefs.DisableAtmosphericFog ? 0f : _smoothedFogState.FogIntensity;
        _heightFogGlobal.fogDistanceStart = _smoothedFogState.FogDistanceStart;
        _heightFogGlobal.fogDistanceEnd = _smoothedFogState.FogDistanceEnd;
        _heightFogGlobal.fogHeightStart = _smoothedFogState.FogHeightStart;
        _heightFogGlobal.fogHeightEnd = _smoothedFogState.FogHeightEnd;
        _heightFogGlobal.directionalIntensity = _smoothedFogState.DirectionalIntensity;
        _heightFogGlobal.directionalColor = _directionalColor;
        _heightFogGlobal.skyboxFogIntensity = _smoothedFogState.SkyboxFogIntensity;
        _heightFogGlobal.noiseIntensity = _smoothedFogState.NoiseIntensity;
#endif
    }

    private void ApplyFogColorRamps(Texture2D ramp, Texture2D rampSecondary, float rampBlend, bool forceUpdate)
    {
        if (!_colorRampStateInitialized || forceUpdate)
        {
            _fromColorRamp = ramp;
            _fromColorRampSecondary = rampSecondary;
            _fromColorRampBlend = rampBlend;
            _toColorRamp = ramp;
            _toColorRampSecondary = rampSecondary;
            _toColorRampBlend = rampBlend;
            _colorRampTransitionPct = 1f;
            _colorRampStateInitialized = true;
        }
        else
        {
            var hasTargetChanged =
                _toColorRamp != ramp ||
                _toColorRampSecondary != rampSecondary ||
                !Mathf.Approximately(_toColorRampBlend, rampBlend);

            if (hasTargetChanged)
            {
                var useCurrentTargetAsSource = _colorRampTransitionPct >= 0.5f;

                if (useCurrentTargetAsSource)
                {
                    _fromColorRamp = _toColorRamp;
                    _fromColorRampSecondary = _toColorRampSecondary;
                    _fromColorRampBlend = _toColorRampBlend;
                }

                _toColorRamp = ramp;
                _toColorRampSecondary = rampSecondary;
                _toColorRampBlend = rampBlend;
                _colorRampTransitionPct = 0f;
            }

            _colorRampTransitionPct = Mathf.Clamp01(_colorRampTransitionPct + GetFogTransitionStep());
        }

#if BITCRAFT_HEIGHTFOG
        _heightFogGlobal.startColorRamp = _fromColorRamp;
        _heightFogGlobal.startColorRampSecondary = _fromColorRampSecondary;
        _heightFogGlobal.startColorRampBlend = _fromColorRampBlend;
        _heightFogGlobal.endColorRamp = _toColorRamp;
        _heightFogGlobal.endColorRampSecondary = _toColorRampSecondary;
        _heightFogGlobal.endColorRampBlend = _toColorRampBlend;
        _heightFogGlobal.fogColorRampBlend = _colorRampTransitionPct;
#endif
    }

    private void UpdateTerrainCells(HexCoordinates centerCoordinates)
    {
        var scanRadius = Mathf.Max(FogCalculationRadius, VfxRadius);

        var dimension = Dimensions.CurrentDimension;
        if (dimension == null)
        {
            return;
        }

        var minTileX = (int)dimension.DimensionPositionLargeX * TerrainChunkState.Width;
        var minTileZ = (int)dimension.DimensionPositionLargeZ * TerrainChunkState.Height;
        var maxTileX = minTileX + (int)dimension.DimensionSizeLargeX * TerrainChunkState.Width;
        var maxTileZ = minTileZ + (int)dimension.DimensionSizeLargeZ * TerrainChunkState.Height;

        var firstOffset = Player.Local.LargeHexTileCoordinates.ToOffsetCoordinates();
        var x = Mathf.Max(minTileX, firstOffset.X - scanRadius);
        var z = Mathf.Max(minTileZ, firstOffset.Z - scanRadius);
        firstOffset = new OffsetCoordinates(x, z, Dimensions.OVERWORLD);

        // This job will populate newTileHashes and deletedTileHashes
        var newTilesHashes = new NativeHashSet<long>(scanRadius * scanRadius * 4, Allocator.TempJob);
        var deletedTilesHashes = new NativeHashMap<long, int>(scanRadius * scanRadius * 4, Allocator.TempJob);
        var job1 = new FindTileDeltaJob(_knownTiles, newTilesHashes, deletedTilesHashes)
        {
            maxDistance = scanRadius,
            center = centerCoordinates,
            firstOffset = firstOffset,
            regionWidth = scanRadius * 2,
            maxX = maxTileX,
            maxZ = maxTileZ,
        };

        var handle1 = job1.Schedule();
        handle1.Complete();

        foreach (var hash in deletedTilesHashes)
        {
            DespawnVfx(hash.Key);
            _cells.Remove(hash.Key);
        }

        foreach (var hash in newTilesHashes)
        {
            var coord = HexCoordinates.FromHashCode(hash);
            var lc = (LargeHexTile)coord;
            TerrainChunks.TryGetElevation(lc, out int elevation);
            TerrainChunks.TryGetBiomes(lc, out var biomes);
            var density = TerrainChunks.GetBiomeDensity(lc);

            var pos = TerrainCell.GetPosition(coord, elevation);
            _cells[hash] = new CellState(coord, pos, biomes, density, Random.Range(0f, _spawnDelay.x));
        }

        newTilesHashes.Dispose();
        deletedTilesHashes.Dispose();
    }

    private void DespawnVfx(long cellHash)
    {
        var cell = _cells[cellHash];
        if (cell.VfxHashcode != 0)
        {
            var vfxData = _spawnedVfx[cell.VfxHashcode];
            Vfx.Release(vfxData.vfx);
            _spawnedVfx.Remove(cell.VfxHashcode);
            cell.VfxHashcode = 0;
            _cells[cellHash] = cell;
        }
    }

    private void SpawnVfx(VfxInstance instanceData)
    {
        // Biome ambience is purely decorative; skip spawning it entirely while disabled.
        if (ParticleEffects.IsDisabled(ParticleCategory.Biomes))
        {
            return;
        }

        var cell = _cells[instanceData.cellHash];
        if (cell.VfxHashcode == 0)
        {
            if (!TerrainChunks.TryGetPosition((LargeHexTile)cell.Coordinates, out var position))
            {
                return;
            }

            var vfx = MainSceneController.Shared.HexTerrainData.LayersData[instanceData.biome].Vfx[instanceData.index];
            var vfxInstance = Vfx.CreateInstance(vfx.vfxId, gameObject);
            vfxInstance.transform.position = position;
            if (vfx.rotateTowardsWind)
            {
                vfxInstance.transform.forward = WindSystem.GetDirection(vfxInstance.transform.position);
            }
            cell.VfxHashcode = vfxInstance.GetHashCode();
            _cells[instanceData.cellHash] = cell;
            _spawnedVfx[vfxInstance.GetHashCode()] = new VfxState { vfx = vfxInstance, vfxId = vfx.vfxId.key };
        }
    }

    public void PollEnvironment(bool forceUpdate)
    {
        if (Player.Local == null || Player.Local.Dimension != Dimensions.OVERWORLD)
        {
            return;
        }

        float t1 = Time.realtimeSinceStartup;

        var cameraTile = LargeHexTile.FromPosition(Camera.main.transform.position, Dimensions.OVERWORLD).Coordinates;

        if (_lastHexCoordinates != cameraTile)
        {
            _lastHexCoordinates = cameraTile;
            UpdateTerrainCells(cameraTile);
        }

        var job1 = new ScanSurroundingsJob(_vfxSettings, _cells, _jobOutput, _disposedVfx, _generatedVfx, _fogDrawDistance)
        {
            playerFacing = Camera.main.transform.forward,
            playerPosition = Camera.main.transform.position,
            numBiomes = _biomesCount,
            time = Time.realtimeSinceStartup,
            spawnDelay = _spawnDelay,
            vfxRadius = VfxRadius,
            playerCoord = LargeHexTile.FromPosition(Camera.main.transform.position, Dimensions.OVERWORLD).Coordinates,
        };

        var handle1 = job1.Schedule();
        handle1.Complete();

        // Despawn all Vfx
        foreach (var cellHash in _disposedVfx)
        {
            DespawnVfx(cellHash);
        }

        // Spawn all new vfx
        foreach (var vfxInstanceData in _generatedVfx)
        {
            SpawnVfx(vfxInstanceData);
        }

        float startFogIntensity = 0f;
        float startFogDistanceStart = 0f;
        float startFogDistanceEnd = 0f;
        float startFogHeightStart = 0f;
        float startFogHeightEnd = 0f;
        float startDirectionalIntensity = 0f;
        Color startDirectionalColor = Color.white;
        float startSkyboxFogIntensity = 0f;
        float startNoiseIntensity = 0f;

        float endFogIntensity = 0f;
        float endFogDistanceStart = 0f;
        float endFogDistanceEnd = 0f;
        float endFogHeightStart = 0f;
        float endFogHeightEnd = 0f;
        float endDirectionalIntensity = 0f;
        Color endDirectionalColor = Color.white;
        float endSkyboxFogIntensity = 0f;
        float endNoiseIntensity = 0f;

        Texture2D targetColorRamp = null;
        Texture2D targetColorRampSecondary = null;
        float startColorRampBlend = 0f;
        float globalRampBlend = 0f;

        //Update positions and calculate distance between camera and player
        Transform cameraTransform = Camera.main.transform;

        if (playerTransform != null && cameraTransform != null)
        {
            // Calculate the distance between player and camera
            float distance = Vector3.Distance(playerTransform.position, cameraTransform.position);
            playerCameraDistanceNormalized = Mathf.Clamp((distance / 100f), 0f, 1f);

            //Debug.Log("Distance between player and camera: " + distance + "Ratio:" + playerCameraDistanceNormalized);

        }
        else
        {
            Debug.LogError("Player.Local or Camera.main is null. Make sure they are properly set in your game.");
        }

        // Lerp the top two biomes for both start and end
        for (int i = 0; i < 2; i++)
        {
            var biome1 = (int)(i == 0 ? _jobOutput[0] : _jobOutput[3]);
            var biome2 = (int)(i == 0 ? _jobOutput[1] : _jobOutput[4]);
            if (biome1 == 0)
            {
                // Default to character's current biome. This means that no tile of a different biome could be found outside min range
                if (TerrainChunks.TryGetBiome(Player.Local.LargeHexTileCoordinates, out var biome))
                {
                    biome1 = (int)biome;
                }
            }
            if (biome2 == 0)
            {
                // Default to character's current biome. This means that no tile of a different biome could be found outside min range
                if (TerrainChunks.TryGetBiome(Player.Local.LargeHexTileCoordinates, out var biome))
                {
                    biome2 = (int)biome;
                }
            }

            var pct = i == 0 ? _jobOutput[2] : _jobOutput[5];

            var terrainData1 = MainSceneController.Shared.HexTerrainData.LayersData[biome1];
            var terrainData2 = MainSceneController.Shared.HexTerrainData.LayersData[biome2];

            var intensity = Mathf.Lerp(terrainData1.Fog.intensity, terrainData2.Fog.intensity, pct);
            //            var distanceStart = Mathf.Lerp(_fogDrawDistance[biome1].x, _fogDrawDistance[biome2].x, pct) * HexMetrics.TerrainOuterRadius;
            //            var distanceStart = Mathf.Lerp(_fogDrawDistance[biome1].x * (playerCameraDistanceNormalized * playerDistanceOffsetMultiplierStart), _fogDrawDistance[biome2].x * (playerCameraDistanceNormalized * playerDistanceOffsetMultiplierStart), pct) * HexMetrics.TerrainOuterRadius;
            //            var distanceEnd = Mathf.Lerp(_fogDrawDistance[biome1].z * (playerCameraDistanceNormalized * playerDistanceOffsetMultiplierEnd), _fogDrawDistance[biome2].z * (playerCameraDistanceNormalized * playerDistanceOffsetMultiplierEnd), pct) * HexMetrics.TerrainOuterRadius;
            var distanceStart = Mathf.Lerp(_fogDrawDistance[biome1].x, _fogDrawDistance[biome2].x, pct) * HexMetrics.TerrainOuterRadius;
            var distanceEnd = Mathf.Lerp(_fogDrawDistance[biome1].z, _fogDrawDistance[biome2].z, pct) * HexMetrics.TerrainOuterRadius;

            var heightStart = Mathf.Lerp(terrainData1.Fog.fogHeight.x, terrainData2.Fog.fogHeight.x, pct);
            var heightEnd = Mathf.Lerp(terrainData1.Fog.fogHeight.y, terrainData2.Fog.fogHeight.y, pct);
            var dirIntensity = Mathf.Lerp(terrainData1.Fog.directionalIntensity, terrainData2.Fog.directionalIntensity, pct);
            var dirColor = Color.Lerp(terrainData1.Fog.directionalColor, terrainData2.Fog.directionalColor, pct);
            var skyboxIntensity = Mathf.Lerp(terrainData1.Fog.skyboxIntensity, terrainData2.Fog.skyboxIntensity, pct);
            var noise = Mathf.Lerp(terrainData1.Fog.noiseIntensity, terrainData2.Fog.noiseIntensity, pct);

            if (i == 0)
            {
                startFogIntensity = intensity;
                startFogDistanceStart = distanceStart;
                startFogDistanceEnd = distanceEnd;
                startFogHeightStart = heightStart;
                startFogHeightEnd = heightEnd;
                startDirectionalIntensity = dirIntensity;
                startDirectionalColor = dirColor;
                startSkyboxFogIntensity = skyboxIntensity;
                startNoiseIntensity = noise;
                startColorRampBlend = pct;
                targetColorRamp = terrainData1.Fog.dayRamp;
                targetColorRampSecondary = terrainData2.Fog.dayRamp;
            }
            else
            {
                var globalPct = _jobOutput[6];
                endFogIntensity = intensity;
                endFogDistanceStart = distanceStart;
                endFogDistanceEnd = distanceEnd;
                endFogHeightStart = heightStart;
                endFogHeightEnd = heightEnd;
                endDirectionalIntensity = dirIntensity;
                endDirectionalColor = dirColor;
                endSkyboxFogIntensity = skyboxIntensity;
                endNoiseIntensity = noise;
                globalRampBlend = globalPct;
            }
        }

        var targetFogIntensity = Mathf.Lerp(startFogIntensity, endFogIntensity, globalRampBlend);
        var targetFogDistanceStart = Mathf.Lerp(startFogDistanceStart, endFogDistanceStart, globalRampBlend);
        var targetFogDistanceEnd = Mathf.Lerp(startFogDistanceEnd, endFogDistanceEnd, globalRampBlend);
        var targetFogHeightStart = Mathf.Lerp(startFogHeightStart, endFogHeightStart, globalRampBlend);
        var targetFogHeightEnd = Mathf.Lerp(startFogHeightEnd, endFogHeightEnd, globalRampBlend);
        var targetDirectionalIntensity = Mathf.Lerp(startDirectionalIntensity, endDirectionalIntensity, globalRampBlend);
        var targetDirectionalColor = Color.Lerp(startDirectionalColor, endDirectionalColor, globalRampBlend);
        var targetSkyboxFogIntensity = Mathf.Lerp(startSkyboxFogIntensity, endSkyboxFogIntensity, globalRampBlend);
        var targetNoiseIntensity = Mathf.Lerp(startNoiseIntensity, endNoiseIntensity, globalRampBlend);

        if (targetColorRamp == null)
        {
            if (TerrainChunks.TryGetBiome(Player.Local.LargeHexTileCoordinates, out var currentBiome))
            {
                targetColorRamp = MainSceneController.Shared.HexTerrainData.LayersData[(int)currentBiome].Fog.dayRamp;
            }
        }

        if (targetColorRampSecondary == null)
        {
            targetColorRampSecondary = targetColorRamp;
        }

        ApplyFogState(
            targetFogIntensity,
            targetFogDistanceStart,
            targetFogDistanceEnd,
            targetFogHeightStart,
            targetFogHeightEnd,
            targetDirectionalIntensity,
            targetDirectionalColor,
            targetSkyboxFogIntensity,
            targetNoiseIntensity,
            forceUpdate
        );
        ApplyFogColorRamps(targetColorRamp, targetColorRampSecondary, startColorRampBlend, forceUpdate);

        //Update fog and directional light color for skybox shader -- TODO? How does it work now?
        //Shader.SetGlobalColor("_fogEndColor", _heightFogGlobal.fogColorEnd);

        if (_dayNightCycle != null)
        {
            _directionalColor = _dayNightCycle.UpdateSunlight(_directionalColor, forceUpdate);
        }
#if BITCRAFT_HEIGHTFOG
        _heightFogGlobal.directionalColor = _directionalColor;
#endif
        Shader.SetGlobalColor("_directionalColor", _directionalColor);

        float t2 = Time.realtimeSinceStartup;

#if UNITY_EDITOR
        _debugStats.ms = (t2 - t1) * 1000f;
        _debugStats.biomeStart1 = (Biome)_jobOutput[0];
        _debugStats.biomeStart2 = (Biome)_jobOutput[1];
        _debugStats.biomeStartBlend = _jobOutput[2];
        _debugStats.biomeEnd1 = (Biome)_jobOutput[3];
        _debugStats.biomeEnd2 = (Biome)_jobOutput[4];
        _debugStats.biomeEndBlend = _jobOutput[5];
        _debugStats.globalBlend = _jobOutput[6];
#endif
    }

    private void LateUpdate()
    {
        if (Player.Local == null)
        {
            return;
        }

        var reset = false;

#if UNITY_EDITOR
        reset |= _cachedSpawnDelay != _spawnDelay;
        reset |= _cachedVfxRadius != _vfxRadius;
        reset |= _cachedFogCalculationRadius != _fogCalculationRadius;
#endif

        reset |= _cachedResolution != UserPrefs.Quality;

        if (reset)
        {
            Init();
        }

        PollEnvironment(false);
        if (_cloudPlane != null)
        {
            _cloudPlane.transform.position = Player.Local.transform.position + Vector3.up * _cloudHeight;
        }
        // Update fog density based on quality settings
        if (_densityByQualitySettings != null && _densityByQualitySettings.Length > 0 && _cachedResolution < _densityByQualitySettings.Length)
        {
            RenderSettings.fogDensity = _densityByQualitySettings[_cachedResolution];
        }
    }

    public void UpdateVisibility()
    {
        var curDimension = Dimensions.CurrentDimension;
        gameObject.SetActive(curDimension.DimensionType == DimensionType.Overworld);
        if (curDimension.DimensionType == DimensionType.Overworld)
        {
            _dayNightCycle.Sun.gameObject.SetActive(true);
        }
        else
        {
            var instance = InteriorInstanceDesc.Get(curDimension.InteriorInstanceId);
            _dayNightCycle.Sun.gameObject.SetActive(instance?.DefaultLighting ?? true);
            PollEnvironment(true); //Update won't run, but we need to move "sun" to the correct position
        }
    }



    [BurstCompile(CompileSynchronously = true, FloatMode = FloatMode.Fast, FloatPrecision = FloatPrecision.Low)]
    internal struct ScanSurroundingsJob : IJob
    {
        // in
        public float time;
        public Vector3 playerPosition;
        public Vector3 playerFacing;
        public int numBiomes;
        public Vector2 spawnDelay;
        public int vfxRadius;
        public HexCoordinates playerCoord;

        [ReadOnly]
        private NativeArray<JobVfxSettings> vfxSettings;
        [ReadOnly]
        private NativeArray<Vector3Int> fogDrawDistance;

        // In/Out
        private NativeHashMap<long, CellState> cellData;

        // Out
        private NativeArray<float> outputData;          // startBiome1, startBiome2, startBiomeBlend, endBiome1, endBiome2, endBiomeBlend
        private NativeList<long> disposeVfx;            // cell hashcode to recycle vfx
        private NativeList<VfxInstance> generateVfx;

        internal ScanSurroundingsJob(
            NativeArray<JobVfxSettings> vfxSettings,
            NativeHashMap<long, CellState> cellData,
            NativeArray<float> outputData,
            NativeList<long> disposeVfx,
            NativeList<VfxInstance> generateVfx,
            NativeArray<Vector3Int> fogDrawDistance
        )
        {
            time = default;
            playerPosition = default;
            playerFacing = default;
            numBiomes = default;
            spawnDelay = default;
            vfxRadius = default;
            playerCoord = default;


            this.vfxSettings = vfxSettings;
            this.cellData = cellData;
            this.outputData = outputData;
            this.disposeVfx = disposeVfx;
            this.generateVfx = generateVfx;
            this.fogDrawDistance = fogDrawDistance;
        }

        public void Execute()
        {
            var seed = (uint)(time * 1000);
            var rnd = new Unity.Mathematics.Random(seed);

            var biomeStartWeight = new NativeArray<float>(numBiomes, Allocator.Temp);
            var biomeEndWeight = new NativeArray<float>(numBiomes, Allocator.Temp);

            disposeVfx.Clear();
            generateVfx.Clear();

            // Calculate weights
            playerFacing.y = 0f;
            playerPosition.y = 0f;

            var cellArray = cellData.GetValueArray(Allocator.Temp);
            for (int i = 0; i < cellArray.Length; i++)
            {
                var cell = cellArray[i];
                var dist = cell.Coordinates.DistanceTo(playerCoord);

                Vector3 hexPosition = cell.Position;
                hexPosition.y = 0f;

                float dot = Vector3.Dot(playerFacing, (hexPosition - playerPosition).normalized);
                for (int j = 0; j < 4; j++)
                {
                    var biome = (int)(cell.Biomes >> (j * 8)) & 0xFF;
                    if (biome != 0)
                    {

                        var density = (float)((cell.Density >> (j * 8)) & 0xFF) / 128;
                        if (dot > 0 && dist >= fogDrawDistance[biome].x && dist <= fogDrawDistance[biome].y)
                        {
                            var depthPct = Mathf.Min(1f, (dist - fogDrawDistance[biome].x) / (fogDrawDistance[biome].y - fogDrawDistance[biome].x));
                            biomeStartWeight[biome] += dot * density * (1f - depthPct);
                            biomeEndWeight[biome] += dot * density * depthPct;
                        }

                        if (dist <= vfxRadius)
                        {
                            if (time > cell.VfxNextUpdate)
                            {
                                if (cell.VfxHashcode != 0)
                                {
                                    // Cell had a vfx, we dispose of it. Maybe a vfx will spawn on the next frame.
                                    disposeVfx.Add(cell.Coordinates.GetLongHashCode());
                                }
                                else
                                {
                                    // We reached the next update time to roll for vfx.
                                    foreach (var settings in vfxSettings)
                                    {
                                        if (settings.biome == biome)
                                        {
                                            var roll = rnd.NextFloat(1f);
                                            if (roll < settings.density * density)
                                            {
                                                cell.VfxIndex = settings.index;
                                                var before = cell.VfxNextUpdate;
                                                cell.VfxNextUpdate = time + rnd.NextFloat(settings.despawnTime.x, settings.despawnTime.y);
                                                generateVfx.Add(new VfxInstance { biome = settings.biome, index = settings.index, cellHash = cell.Coordinates.GetLongHashCode() });
                                                cellData[cell.Coordinates.GetLongHashCode()] = cell;
                                                break;
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
                if (dist <= vfxRadius && time > cell.VfxNextUpdate)
                {
                    // No vfx was rolled on this tile this time in any biome. How sad.
                    cell.VfxNextUpdate = time + rnd.NextFloat(spawnDelay.x, spawnDelay.y);
                    cellData[cell.Coordinates.GetLongHashCode()] = cell;
                }
            }
            cellArray.Dispose();

            float startCombinedWeight = 0f;
            // Lerp the top two biomes for both start and end
            for (int i = 0; i < 2; i++)
            {
                var map = i == 0 ? biomeStartWeight : biomeEndWeight;

                float first = 0f;
                float second = 0f;
                int firstBiome = 0;
                int secondBiome = 0;

                for (int k = 0; k < map.Length; k++)
                {
                    if (map[k] > first)
                    {
                        second = first;
                        secondBiome = firstBiome;
                        first = map[k];
                        firstBiome = k;
                    }
                    else if (map[k] > second)
                    {
                        second = map[k];
                        secondBiome = k;
                    }
                }

                float combinedWeight = first + second;
                float pct = combinedWeight > 0f ? first / combinedWeight : 0f;
                if (i == 0)
                {
                    outputData[0] = firstBiome;
                    outputData[1] = secondBiome;
                    outputData[2] = 1f - pct;
                    startCombinedWeight = combinedWeight;
                }
                else
                {
                    outputData[3] = firstBiome;
                    outputData[4] = secondBiome;
                    outputData[5] = 1f - pct;
                    outputData[6] = (combinedWeight + startCombinedWeight) > 0f ? combinedWeight / (combinedWeight + startCombinedWeight) : 0f;
                }
            }

            biomeStartWeight.Dispose();
            biomeEndWeight.Dispose();

        }
    }

}