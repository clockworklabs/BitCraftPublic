using BitCraft.Tools;
using lisandroct.Core.Utils;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft.Multiplatform;
#if GPU_INSTANCER
using GPUInstancer;
#endif

namespace BitCraft
{
    public struct HexRaycastResult
    {
        public bool DidHit;
        public float DistanceToHit;
        public float DistanceToHitSeabed;
        public Vector3 HitPoint;
        public LargeHexTile HitTile;
        public HexDirection? SideHit;
        public bool HitWater;
    }

    [ExecuteInEditMode]
    public class HexTerrain : MonoBehaviour
    {
        public static HexTerrain Instance { get; private set; }

        // Logically water level is an int, however for aesthetical purposes we want it to be more granular.
        // A generated world can have a water tile right next to a land tile, and internally they could be at the same height.
        // This would look bad, so we visually offset water elevation while still using an int internally.
        // This const is propagated to both water shaders as well as TerrainChunk data for anything that needs "accurate" water level.
        public const float WATER_VISUAL_OFFSET = -0.5f;

        public HexTerrainData Data => _hexTerrainData;
        public int Radius => _radius;

        private HexTerrainMeshBuilder _waterMeshBuilder = new();
        private PlayModeHexTileTerrainBuilder _playModeHexTileTerrainBuilder;
        public PlayModeHexTileTerrainBuilder PlayModeHexTileTerrainBuilder => _playModeHexTileTerrainBuilder;

        public bool IsReadyToRender => !SubscriptionQueries.IsWaitingOnSubscriptionUpdate &&
                                       (_hexTerrainData == null || !_hexTerrainData.IsUpdatingSubscribedTerrain) &&
                                       (_playModeHexTileTerrainBuilder == null || !_playModeHexTileTerrainBuilder.HasPendingGPUInstancerUpdate);
#if UNITY_EDITOR
        private EditModeHexTileTerrainBuilder _editModeHexTileTerrainBuilder;
#endif

        #region Shader Properties

        private static readonly int _spaceSampling = Shader.PropertyToID("_WorldSpaceSampling");
        private static readonly int _samplingOffset = Shader.PropertyToID("_SamplingOffset");
        private static readonly int _hexHeightMap = Shader.PropertyToID("_HexHeightMap");
        private static readonly int _hexTerrainHeightMap = Shader.PropertyToID("_HexTerrainHeightMap");
        private static readonly int _positionVerticalOffset = Shader.PropertyToID("_PositionVerticalOffset");

        // to set globally
        private static readonly int _hexTerrainTextureMap = Shader.PropertyToID("_HexTerrainTextureMap");
        private static readonly int _hexTerrainSamplingOffset = Shader.PropertyToID("_HexTerrainSamplingOffset");
        private static readonly int _hexTerrainTextures = Shader.PropertyToID("_HexTerrainTextures");
        private static readonly int _hexTerrainTextures2 = Shader.PropertyToID("_HexTerrainTextures2");
        private static readonly int _hexTerrainTextureParameters = Shader.PropertyToID("_HexTerrainTextureParameters");

        #endregion

        #region SerializeFields

        [SerializeField, HideInInspector] private HexTerrainData _hexTerrainData;
        [SerializeField, HideInInspector] private int _radius;
        [SerializeField, HideInInspector] private bool _worldSpaceSampling;
        [SerializeField] private MeshRenderer _waterMeshRenderer;
        [SerializeField] private MeshFilter _waterMeshFilter;
        [SerializeField] private GameObject _entityContainer;
        [SerializeField] private MeshRenderer _lowDetailTerrainMeshRenderer;
        [SerializeField] private MeshFilter _lowDetailTerrainMeshFilter;
        [SerializeField] private MeshRenderer _lowDetailWaterMeshRenderer;
        private Texture2DArray _diffuseTextureArray;
        private Texture2DArray _diffuseTextureArray2;
        private Texture2D _textureParameters;
        [SerializeField] private MeshFilter _lowDetailWaterMeshFilter;
        [SerializeField] private GameObject _hexTileTerrain;
        [SerializeField] private GameObject _fallbackHexTilePrefab;
        [SerializeField] private Material[] _debugTerrainMaterials;

        #endregion

        #region Unity Messages
        public void Awake()
        {
            Instance = this;

            FloatingOriginManager.OriginShifted += FloatingOriginManager_OnOriginShifted;
            UserPrefs.EntityRadius.ValueChanged += EntityRadius_OnValueChanged;
        }

        private void OnDestroy()
        {
            _playModeHexTileTerrainBuilder?.ReleaseTopDecorations();
            ReleaseTextureLayers();
            FloatingOriginManager.OriginShifted -= FloatingOriginManager_OnOriginShifted;
            UserPrefs.EntityRadius.ValueChanged -= EntityRadius_OnValueChanged;
        }

        private void LateUpdate()
        {
            _playModeHexTileTerrainBuilder?.LateUpdate();
        }

#if UNITY_EDITOR

        private void OnEnable()
        {
            if (_hexTerrainData == null)
            {
                return;
            }

            SetWorldSpaceSampling();
            SetDataTextures();
            SetTextureLayers();
            SetGlobalShaderVariables();

            if (Application.isPlaying)
            {
                return;
            }

            _hexTerrainData.OnElevationChange += UpdateEntitiesElevation;
            _hexTerrainData.OnLayersDataChange += SetTextureLayers;
            _hexTerrainData.OnLayersDataChange += SetGlobalShaderVariables;
            _hexTerrainData.OnEntitiesDataChange += RenderEntities;
        }

        private void OnDisable()
        {
            if (Application.isPlaying || _hexTerrainData == null)
            {
                return;
            }

            _hexTerrainData.OnElevationChange -= UpdateEntitiesElevation;
            _hexTerrainData.OnLayersDataChange -= SetTextureLayers;
            _hexTerrainData.OnLayersDataChange -= SetGlobalShaderVariables;
            _hexTerrainData.OnEntitiesDataChange -= RenderEntities;
        }

        private void OnDrawGizmosSelected()
        {
            if (_hexTerrainData == null)
            {
                return;
            }

            var worldSize = LargeHexTile.FromOffsetCoordinates(_hexTerrainData.Width, _hexTerrainData.Height, Dimensions.OVERWORLD).ToCenterPosition();
            Gizmos.DrawWireCube(worldSize / 2, worldSize);
        }

#endif

        #endregion

        #region Private Methods

        private void SetupMaterials()
        {
            CreateAndAssignMaterialCopy(_waterMeshRenderer);
            CreateAndAssignMaterialCopy(_lowDetailTerrainMeshRenderer);
            CreateAndAssignMaterialCopy(_lowDetailWaterMeshRenderer);

            _waterMeshRenderer.sharedMaterial.SetFloat(_positionVerticalOffset, WATER_VISUAL_OFFSET);
            _lowDetailWaterMeshRenderer.sharedMaterial.SetFloat(_positionVerticalOffset, WATER_VISUAL_OFFSET);
        }

        private static void CreateAndAssignMaterialCopy(MeshRenderer meshRenderer)
        {
            var materialCopy = new Material(meshRenderer.sharedMaterial);
            materialCopy.name += " (Instance)";

            meshRenderer.sharedMaterial = materialCopy;
        }

        private void SetWorldSpaceSampling()
        {
            if (_worldSpaceSampling)
            {
                Shader.SetGlobalVector(_hexTerrainSamplingOffset, Vector4.zero);
                SetWorldSpaceSampling(_waterMeshRenderer.sharedMaterial, 1, Vector2.zero);
                SetWorldSpaceSampling(_lowDetailTerrainMeshRenderer.sharedMaterial, 1, Vector2.zero);
                SetWorldSpaceSampling(_lowDetailWaterMeshRenderer.sharedMaterial, 1, Vector2.zero);
                return;
            }

            // TODO: Theoretically Sampling Offset should work for world space sampling as well, but that's unimplemented for now
            var offsetCoordinates = new OffsetCoordinates(_hexTerrainData.Width / 2, _hexTerrainData.Height / 2, Dimensions.OVERWORLD);
            var samplingOffset = HexCoordinates.FromOffsetCoordinates(offsetCoordinates.X, offsetCoordinates.Z, Dimensions.OVERWORLD).ToCenterPosition(true).sXZ();

            Shader.SetGlobalVector(_hexTerrainSamplingOffset, new Vector4(samplingOffset.x, samplingOffset.y, 0, 0));
            SetWorldSpaceSampling(_waterMeshRenderer.sharedMaterial, 0, samplingOffset);
            SetWorldSpaceSampling(_lowDetailTerrainMeshRenderer.sharedMaterial, 0, samplingOffset);
            SetWorldSpaceSampling(_lowDetailWaterMeshRenderer.sharedMaterial, 0, samplingOffset);
        }

        private static void SetWorldSpaceSampling(Material material, int worldSpaceSampling, Vector2 samplingOffset)
        {
            material.SetInt(_spaceSampling, worldSpaceSampling);
            material.SetVector(_samplingOffset, samplingOffset);
        }

        private void SetDataTextures()
        {
            _waterMeshRenderer.sharedMaterial.SetTexture(_hexHeightMap, _hexTerrainData.WaterHeightMap);
            _waterMeshRenderer.sharedMaterial.SetTexture(_hexTerrainHeightMap, Data.HeightMap);
            _lowDetailTerrainMeshRenderer.sharedMaterial.SetTexture(_hexHeightMap, _hexTerrainData.HeightMap);
            _lowDetailWaterMeshRenderer.sharedMaterial.SetTexture(_hexHeightMap, _hexTerrainData.WaterHeightMap);
            foreach (var mat in _debugTerrainMaterials)
            {
                mat.SetTexture(_hexHeightMap, _hexTerrainData.WaterHeightMap);
                mat.SetTexture(_hexTerrainHeightMap, Data.HeightMap);
            }
        }

        private void SetTextureLayers()
        {
            if (Multi.Platform == Platform.LinuxServer)
            {
                // Note(bfops): This prevents an exception+crash when running in headless modes.
                // The issue prevented bots & automated testing (see
                // https://github.com/clockworklabs/BitCraftClient/pull/2802).
                return;
            }

            ReleaseTextureLayers();
            _diffuseTextureArray = KeepLoaded(HexTerrainLayer.DiffuseTextureArray(_hexTerrainData.LayersData));
            _diffuseTextureArray2 = KeepLoaded(HexTerrainLayer.DiffuseTextureArray(_hexTerrainData.LayersData, true));
            _textureParameters = KeepLoaded(HexTerrainLayer.TextureParameters(_hexTerrainData.LayersData));

            Shader.SetGlobalTexture(_hexTerrainTextures, _diffuseTextureArray);
            Shader.SetGlobalTexture(_hexTerrainTextures2, _diffuseTextureArray2);
            Shader.SetGlobalTexture(_hexTerrainTextureParameters, _textureParameters);
        }

        // These textures are only bound as global shader textures, which Resources.UnloadUnusedAssets does not count as a
        // reference. Without the flag it destroys them and terrain-coloured foliage falls back to the default gray texture.
        private static T KeepLoaded<T>(T texture) where T : Texture
        {
            if (texture != null)
            {
                texture.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            }

            return texture;
        }

        // Rebuilds and teardown must destroy the previous textures themselves, since the flag above keeps them alive.
        private void ReleaseTextureLayers()
        {
            DestroyRuntimeTexture(ref _diffuseTextureArray);
            DestroyRuntimeTexture(ref _diffuseTextureArray2);
            DestroyRuntimeTexture(ref _textureParameters);
        }

        private static void DestroyRuntimeTexture<T>(ref T texture) where T : Texture
        {
            if (texture == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(texture);
            }
            else
            {
                DestroyImmediate(texture);
            }

            texture = null;
        }

        private void SetGlobalShaderVariables()
        {
            var origin = _hexTerrainData.SubscribedTerrainOrigin;
            Shader.SetGlobalVector("_SubscribedTerrainOrigin", new Vector4(origin.x, origin.y, _hexTerrainData.UsesSubscribedTerrain ? 1 : 0, 0));

            Shader.SetGlobalTexture(_hexHeightMap, _hexTerrainData.WaterHeightMap);
            Shader.SetGlobalTexture(_hexTerrainHeightMap, _hexTerrainData.HeightMap);
            Shader.SetGlobalTexture(_hexTerrainTextureMap, _hexTerrainData.LayersMap);
        }

        private void BuildWaterMesh(System.Action onFinished = null)
        {
            _waterMeshBuilder.CreateMesh(mesh =>
            {
                mesh.name = "WaterMesh";

                Destroy(_waterMeshFilter.sharedMesh);
                _waterMeshFilter.sharedMesh = mesh;
                onFinished?.Invoke();
            }, _radius);
        }

        private void BuildLowDetailTerrainAndWaterMesh()
        {
            var outerRadius = (SubscriptionQueries.TerrainChunkRadius + 1) * TerrainChunkState.Width;

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                outerRadius = 128;
            }
#endif

            var lowDetailMesh = LowDetailHexTerrainMeshBuilder.BuildMesh(_radius - 2, outerRadius);
            Destroy(_lowDetailTerrainMeshFilter.sharedMesh);
            _lowDetailTerrainMeshFilter.sharedMesh = lowDetailMesh;
            _lowDetailWaterMeshFilter.sharedMesh = lowDetailMesh;
        }

        private void RenderEntities()
        {
            for (var i = _entityContainer.transform.childCount - 1; i >= 0; i--)
            {
                var child = _entityContainer.transform.GetChild(i).gameObject;
#if UNITY_EDITOR
                if (Application.isPlaying)
                {
                    Destroy(child);
                }
                else
                {
                    DestroyImmediate(child);
                }
#else
                Destroy(child);
#endif
            }

            if (_hexTerrainData == null || _hexTerrainData.EntityData == null || _hexTerrainData.EntityData.EntityInstances == null)
            {
                return;
            }

            for (int i = 0, n = _hexTerrainData.EntityData.EntityInstances.Count; i < n; i++)
            {
                var instance = _hexTerrainData.EntityData.EntityInstances[i];
                var coords = instance.location;
                var elevation = _hexTerrainData.GetElevation(coords.TerrainCoordinates().Item1);
                var offsetCoordinates = coords.ToOffsetCoordinates();

                var hexCoordinates = HexCoordinates.FromOffsetCoordinates(offsetCoordinates.X, offsetCoordinates.Z, Dimensions.CurrentDimensionId);
                var position = hexCoordinates.ToCenterPosition(false, elevation);

                var entityIndex = instance.entityIndex;
                var entity = _hexTerrainData.EntityData.Entities[entityIndex];
                var obj = Instantiate(entity.prefab, _entityContainer.transform);
                obj.transform.position = position;
                obj.transform.localScale = new Vector3(instance.widthScale, instance.heightScale, instance.widthScale);
                obj.transform.localRotation = Quaternion.Euler(0f, instance.rotation, 0f);
            }

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(gameObject);
            }
#endif
        }

        private void RenderInterior(System.Action onFinished = null)
        {
            InteriorMeshGenerator.Instance.DestroyCurrentObjects();
            var go = InteriorMeshGenerator.Instance.CreateGameObjectForCurrentDimension(onFinished);
            if (go != null)
            {
                SetMeshesEnabled(false);
            }
        }

        private void MoveLowDetailAndWaterMeshes(Vector3 newPosition)
        {
            _waterMeshRenderer.transform.position = newPosition;
            _entityContainer.transform.position = newPosition;
            _lowDetailTerrainMeshRenderer.transform.position = newPosition;
            _lowDetailWaterMeshRenderer.transform.position = newPosition;
        }

        #endregion

        #region Public Methods

        /// <param name="gpuInstancerPrefabManager">The scene's GPUInstancerPrefabManager, or null to use the built-in instanced renderer.</param>
        public void Init(HexTerrainData hexTerrainData, Object gpuInstancerPrefabManager, LargeHexTile origin, int radius, bool worldSpaceSampling = true)
        {
            if (hexTerrainData == null || radius == 0)
            {
                return;
            }

            _hexTerrainData = hexTerrainData;
            _radius = radius;
            _worldSpaceSampling = worldSpaceSampling;
            _playModeHexTileTerrainBuilder = new PlayModeHexTileTerrainBuilder(TerrainInstanceRenderer.Create(gpuInstancerPrefabManager), _hexTileTerrain.transform, _fallbackHexTilePrefab, hexTerrainData, origin, radius);

            BuildWaterMesh();
            BuildLowDetailTerrainAndWaterMesh();
            SetupMaterials();
            SetWorldSpaceSampling();
            SetDataTextures();
            SetTextureLayers();
            SetGlobalShaderVariables();
            RenderEntities();
            RenderInterior();
            MoveLowDetailAndWaterMeshes(origin.ToCenterPosition());
        }

        public void ForceRefresh(System.Action onFinished = null)
        {
            int asyncLoads = 3; //2 async calls + 1 for current method (not technically async, but it makes callbacks clean)

            void onAsyncLoadFinished()
            {
                asyncLoads--;
                if (asyncLoads == 0)
                {
                    onFinished?.Invoke();
                }
            }

            BuildWaterMesh(onAsyncLoadFinished);
            BuildLowDetailTerrainAndWaterMesh();

            RenderEntities();
            RenderInterior(onAsyncLoadFinished);

            onAsyncLoadFinished();
        }

        public void SetMeshesEnabled(bool enabled)
        {
            _waterMeshRenderer.enabled = enabled;
            _lowDetailTerrainMeshRenderer.enabled = enabled;
            _lowDetailWaterMeshRenderer.enabled = enabled;
            _hexTileTerrain.SetActive(enabled);
        }

        public void SetWaterEnabled(bool enabled)
        {
            _waterMeshRenderer.enabled = enabled;
            _lowDetailWaterMeshRenderer.enabled = enabled;
        }

        public void SetTerrainEnabled(bool enabled)
        {
            _lowDetailTerrainMeshRenderer.enabled = enabled;
            _hexTileTerrain.SetActive(enabled);
        }

        public bool Raycast(Ray ray, uint dimension, out HexRaycastResult result, bool evaluateWater = true, int maxSteps = 1000, float maxDist = 1000)
        {
            var basePlane = new Plane(Vector3.up, transform.position);
            var rayIntersectsBasePlane = basePlane.Raycast(ray, out var distToBasePlane);
            if (rayIntersectsBasePlane)
            {
                maxDist = distToBasePlane;
            }

            var sampleOffset = _worldSpaceSampling ? Vector3.zero : transform.position;

            var previousStepUnderground = true;
            var step = maxDist / (maxSteps / 2);
            var refineStep = step / (maxSteps / 2);
            for (var i = 0; i != maxSteps / 2 + 1; ++i)
            {
                var sample = ray.GetPoint(step * i);
                var coord = HexCoordinates.FromPosition(sample - sampleOffset, dimension, true);
                var terrainHeight = evaluateWater
                    ? _hexTerrainData.GetElevationWaterLevelMax(coord)
                    : _hexTerrainData.GetElevation(coord);

                var isUnderground = terrainHeight > sample.y;
                var validCollision = isUnderground & !previousStepUnderground;
                previousStepUnderground = isUnderground;

                if (validCollision)
                {
                    // we hit something, refining collision
                    for (var j = 1; j != maxSteps / 2 + 1; ++j)
                    {
                        sample = ray.GetPoint(step * (i - 1) + refineStep * j);
                        coord = HexCoordinates.FromPosition(sample - sampleOffset, dimension, true);
                        terrainHeight = evaluateWater
                            ? _hexTerrainData.GetElevationWaterLevelMax(coord)
                            : _hexTerrainData.GetElevation(coord);

                        if (terrainHeight > sample.y)
                        {
                            float enter = step * i + refineStep * (j - 1);
                            var hitPoint = ray.GetPoint(enter);
                            var hitTile = LargeHexTile.FromPosition(hitPoint, dimension);

                            HexDirection? side = null;
                            var prevSample = ray.GetPoint(step * (i - 1) + refineStep * (j - 1));
                            var prevCoord = HexCoordinates.FromPosition(prevSample - sampleOffset, dimension, true);
                            bool cameInFromSide = prevCoord != coord;
                            if (cameInFromSide)
                            {
                                Vector3 tileCenter = hitTile.ToCenterPosition();
                                side = HexDirectionExtensions.DirectionOfPoint(tileCenter, hitPoint);
                            }

                            bool hitWater = false;
                            if (evaluateWater)
                            {
                                hitWater = !cameInFromSide && TerrainChunks.IsCellSubmerged(hitTile);
                            }

                            result = new()
                            {
                                DidHit = true,
                                DistanceToHit = enter,
                                HitPoint = hitPoint,
                                HitTile = hitTile,
                                SideHit = side,
                                HitWater = hitWater,
                                DistanceToHitSeabed = Mathf.NegativeInfinity,
                            };

                            if (hitWater)
                            {
                                // Scan underwater
                                ray.origin = ray.origin + ray.direction * result.DistanceToHit;
                                Raycast(ray, dimension, out var underWaterResult, false, maxSteps / 4);
                                result.DistanceToHitSeabed = result.DistanceToHit + underWaterResult.DistanceToHit;
                            }

                            return true;
                        }
                    }
                }
            }

            // The ray is going up into the sky, return false.
            if (!rayIntersectsBasePlane)
            {
                result = new();
                return false;
            }

            // No collision until we reached sea level, we must have hit water
            var point = ray.GetPoint(distToBasePlane);
            var tile = LargeHexTile.FromPosition(point, dimension);
            result = new()
            {
                DidHit = true,
                DistanceToHit = distToBasePlane,
                HitPoint = point,
                HitTile = tile,
                SideHit = null,
                HitWater = true,
            };

            // Scan underwater
            ray.origin = ray.origin + ray.direction * result.DistanceToHit;
            Raycast(ray, dimension, out var underWaterResult2, false, maxSteps / 4);
            result.DistanceToHitSeabed = result.DistanceToHit + underWaterResult2.DistanceToHit;

            return true;
        }

        public static bool RaycastOnGrid(Vector2 start, Vector2 end, uint dimension, System.Func<SmallHexTile, SmallHexTile, bool> canTransition)
        {
            //For SmallHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = SmallHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            var radius2 = HexMetrics.OuterRadius * HexMetrics.OuterRadius;
            float processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in raycast");
                }
                var center = startTile.ToCenterPositionVector2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                float tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                float d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                float thc = Mathf.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                float t1 = tca + thc;
                var max = Mathf.Max(t1 + 0.01f, 0.01f); //Ensure we're getting next tile

                SmallHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (TileRayIntersection(orig, orig + dir * HexMetrics.OuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = SmallHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile) ||
                            !canTransition(startTile, nextTile))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = SmallHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                if (!canTransition(startTile, nextTile))
                {
                    return false;
                }
                startTile = nextTile;
                i++;
            }

            return true;
        }

        public static bool RaycastOnGrid(Vector2 start, Vector2 end, uint dimension, RaycastOnGridDelegate<SmallHexTile> canTransition)
        {
            //For SmallHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = SmallHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            var radius2 = HexMetrics.OuterRadius * HexMetrics.OuterRadius;
            float processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in raycast");
                }
                var center = startTile.ToCenterPositionVector2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                float tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                float d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                float thc = Mathf.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                float t1 = tca + thc;
                var max = Mathf.Max(t1 + 0.01f, 0.01f); //Ensure we're getting next tile

                SmallHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (TileRayIntersection(orig, orig + dir * HexMetrics.OuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        var origToPass = orig - dir * 0.1f; //intersection might be VERY close to origin, so we offset it
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = SmallHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile) ||
                            !canTransition(startTile, nextTile, origToPass, intersection))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = SmallHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                var prevOrig = start + dir * prevProcessedMagniture;
                if (!canTransition(startTile, nextTile, prevOrig, orig))
                {
                    return false;
                }
                startTile = nextTile;
                i++;
            }

            return true;
        }

        public delegate bool RaycastOnGridDelegate<T>(T startTile, T endTile, Vector2 startPosition, Vector2 endPosition) where T : struct;
        public static bool RaycastOnLargeGrid(Vector2 start, Vector2 end, uint dimension, RaycastOnGridDelegate<LargeHexTile> canTransition)
        {
            //For LargeHexTiles
            //Assumes tiles are circles (outer hex radius) and runs ray-circle intersection on rays that always originate inside circles
            if (start == end)
            {
                return true;
            }

            var startTile = LargeHexTile.FromPosition(start, dimension);
            var orig = start;
            var diff = end - start;
            var magnitude = diff.magnitude;
            var dir = diff / magnitude;
            var radius2 = HexMetrics.TerrainOuterRadius * HexMetrics.TerrainOuterRadius;
            float processedMagnitude = 0;
            var dimensionDesc = DimensionDescriptionState.Get(dimension);

            int i = 0;
            while (true)
            {
                if (i > 1000) //TODOn't Infinite loop safeguard
                {
                    throw new System.Exception("Infinite loop in LHT raycast");
                }
                var center = startTile.ToCenterPosition2();

                //https://www.scratchapixel.com/lessons/3d-basic-rendering/minimal-ray-tracer-rendering-simple-shapes/ray-sphere-intersection
                // geometric solution
                var L = center - orig;
                float tca = Vector2.Dot(L, dir);
                // if (tca < 0) return false;
                float d = L.sqrMagnitude - tca * tca;
                // if (d > radius2) return false; //Our ray starts inside the circle so there's always 1 intersection point
                float thc = Mathf.Sqrt(radius2 - d);

                //Solutions
                //Since ray starts inside the circle one point is guaranteed to be behind the ray and one in front of it
                //float t0 = tca - thc; //This is always behind ray in our case
                float t1 = tca + thc;
                var max = Mathf.Max(t1 + 0.01f, 0.01f); //Ensure we're getting next tile

                LargeHexTile nextTile;
                var prevProcessedMagniture = processedMagnitude;
                processedMagnitude += max;
                if (processedMagnitude > magnitude)
                {
                    //There's a chance raycast ended on a different tile, but not far enough to be outside of the circle that we assumed this tile to be
                    if (LargeTileRayIntersection(orig, orig + dir * HexMetrics.TerrainOuterRadius * 2, startTile, out var intersection) &&
                        prevProcessedMagniture + (intersection - orig).magnitude <= magnitude)
                    {
                        var origToPass = orig - dir * 0.1f; //intersection might be VERY close to origin, so we offset it
                        intersection += dir * 0.1f; //Ensure we're getting next tile
                        nextTile = LargeHexTile.FromPosition(intersection, dimension);
                        if (!Dimensions.IsInBounds(dimensionDesc, nextTile.CenterTile) ||
                            !canTransition(startTile, nextTile, origToPass, intersection))
                        {
                            return false;
                        }
                    }
                    break;
                }

                orig = start + dir * processedMagnitude;
                nextTile = LargeHexTile.FromPosition(orig, dimension);

                if (!Dimensions.IsInBounds(dimensionDesc, nextTile))
                {
                    return false;
                }

                var prevOrig = start + dir * prevProcessedMagniture;
                if (!canTransition(startTile, nextTile, prevOrig, orig))
                {
                    return false;
                }

                startTile = nextTile;
                i++;
            }

            return true;
        }

        public static bool CircleCastOnGrid(Vector2 start, Vector2 end, uint dimension, float radius, System.Func<SmallHexTile, SmallHexTile, bool> canTransition)
        {
            //For SmallHexTiles
            //Gets one tangent of circle and walks towards the other tangent in increments of HexMetrics.InnerRadius
            if (start == end)
            {
                return true;
            }
            var dir = (end - start).normalized;
            if (dir == Vector2.zero)
            {
                //start != end but they're closer together than Vector2.normalized's epsilon (1e-5), so it
                //zeroed the direction. There is nothing meaningful to cast over that distance - treat it as
                //the start == end case rather than feeding a zero direction into the tangent maths below.
                return true;
            }
            Vector2 normal = new Vector2(dir.y, -dir.x);
            float curTangentOffset = -radius;

            if (!RaycastOnGrid(start, end + dir * radius, dimension, canTransition)) //Ensure we process center of circlecast. Most invalid cases will fail here
            {
                //Note that we're using end + dir * radius to ensure we can't get too close to buildings / cliffs by walking straight at them
                return false;
            }

            //To make sure circlecast can handle most edge cases we should start all raycasts on the same tile
            //Any rays that are supposed to start outside of that tile will be moved to the edge and expanded to the full range in a second raycast
            //Raycasts would end up looking something like this:
            //          +-------
            //        /
            //start +----------- end
            //        \
            //          +-------
            Vector2 minPoint = TileRayIntersection(start, -normal);
            Vector2 maxPoint = TileRayIntersection(start, normal);
            float minDistance = -(minPoint - start).magnitude + 0.01f;
            float maxDistance = (maxPoint - start).magnitude - 0.01f;
            const float RAYCAST_EXPANSION_DISTANCE = 1f; //Distance over which raycasts that should start outside of current tile expand to their full width
            float circleCastDistance = (end - start).magnitude;

            bool raycastSegment(float curTangentOffset)
            {
                var curTangent = normal * curTangentOffset;
                if (curTangentOffset < minDistance || curTangentOffset > maxDistance) //Modify raycast to start inside start tile
                {
                    float clampedOffset = Mathf.Clamp(curTangentOffset, minDistance, maxDistance);
                    var clampedTangent = normal * clampedOffset;
                    if (circleCastDistance > RAYCAST_EXPANSION_DISTANCE) //Long raycast should be broken into 2 
                    {
                        var raycastExpansionPoint = start + (end - start).normalized * RAYCAST_EXPANSION_DISTANCE + curTangent;
                        if (!RaycastOnGrid(start + clampedTangent, raycastExpansionPoint, dimension, canTransition) ||
                            !RaycastOnGrid(raycastExpansionPoint, end + curTangent, dimension, canTransition))
                        {
                            return false;
                        }
                    }
                    else if (!RaycastOnGrid(start + clampedTangent, end + curTangent, dimension, canTransition)) //Short raycast
                    {
                        return false;
                    }
                }
                else if (!RaycastOnGrid(start + curTangent, end + curTangent, dimension, canTransition)) //Normal raycast
                {
                    return false;
                }

                return true;
            }

            do
            {
                var curTangent = normal * curTangentOffset;
                if (!raycastSegment(curTangentOffset))
                {
                    return false;
                }

                curTangentOffset += HexMetrics.InnerRadius - 0.01f; //Sub a small number to make sure we don't miss any tiles on accident
                if (curTangentOffset >= radius)
                {
                    curTangent = normal * radius;
                    return raycastSegment(radius);
                }
            }
            while (true);
        }

        public static bool CircleCastOnLargeGrid(Vector2 start, Vector2 end, uint dimension, float radius, RaycastOnGridDelegate<LargeHexTile> canTransition)
        {
            //For LargeHexTiles
            //Gets one tangent of circle and walks towards the other tangent in increments of HexMetrics.InnerRadius
            if (start == end)
            {
                return true;
            }
            var dir = (end - start).normalized;
            if (dir == Vector2.zero)
            {
                //start != end but they're closer together than Vector2.normalized's epsilon (1e-5), so it
                //zeroed the direction. There is nothing meaningful to cast over that distance - treat it as
                //the start == end case rather than feeding a zero direction into the tangent maths below.
                return true;
            }
            Vector2 normal = new Vector2(dir.y, -dir.x);
            float curTangentOffset = -radius;

            if (!RaycastOnLargeGrid(start, end + dir * radius, dimension, canTransition)) //Ensure we process center of circlecast. Most invalid cases will fail here
            {
                //Note that we're using end + dir * radius to ensure we can't get too close to buildings / cliffs by walking straight at them
                return false;
            }

            //To make sure circlecast can handle most edge cases we should start all raycasts on the same tile
            //Any rays that are supposed to start outside of that tile will be moved to the edge and expanded to the full range in a second raycast
            //Raycasts would end up looking something like this:
            //          +-------
            //        /
            //start +----------- end
            //        \
            //          +-------
            var startTile = LargeHexTile.FromPosition(start, dimension);
            LargeTileRayIntersection(start, -normal, startTile, out Vector2 minPoint);
            LargeTileRayIntersection(start, normal, startTile, out Vector2 maxPoint);
            float minDistance = -(minPoint - start).magnitude + 0.01f;
            float maxDistance = (maxPoint - start).magnitude - 0.01f;
            const float RAYCAST_EXPANSION_DISTANCE = 1f; //Distance over which raycasts that should start outside of current tile expand to their full width
            float circleCastDistance = (end - start).magnitude;

            bool raycastSegment(float curTangentOffset)
            {
                var curTangent = normal * curTangentOffset;
                if (curTangentOffset < minDistance || curTangentOffset > maxDistance) //Modify raycast to start inside start tile
                {
                    float clampedOffset = Mathf.Clamp(curTangentOffset, minDistance, maxDistance);
                    var clampedTangent = normal * clampedOffset;
                    if (circleCastDistance > RAYCAST_EXPANSION_DISTANCE) //Long raycast should be broken into 2 
                    {
                        var raycastExpansionPoint = start + (end - start).normalized * RAYCAST_EXPANSION_DISTANCE + curTangent;
                        if (!RaycastOnLargeGrid(start + clampedTangent, raycastExpansionPoint, dimension, canTransition) ||
                            !RaycastOnLargeGrid(raycastExpansionPoint, end + curTangent, dimension, canTransition))
                        {
                            return false;
                        }
                    }
                    else if (!RaycastOnLargeGrid(start + clampedTangent, end + curTangent, dimension, canTransition)) //Short raycast
                    {
                        return false;
                    }
                }
                else if (!RaycastOnLargeGrid(start + curTangent, end + curTangent, dimension, canTransition)) //Normal raycast
                {
                    return false;
                }

                return true;
            }

            do
            {
                var curTangent = normal * curTangentOffset;
                if (!raycastSegment(curTangentOffset))
                {
                    return false;
                }

                curTangentOffset += HexMetrics.InnerRadius - 0.01f; //Sub a small number to make sure we don't miss any tiles on accident
                if (curTangentOffset >= radius)
                {
                    curTangent = normal * radius;
                    return raycastSegment(radius);
                }
            }
            while (true);
        }

        public static Vector2 TileRayIntersection(Vector2 start, Vector2 direction)
        {
            if (!TryTileRayIntersection(start, direction, out var intersection))
            {
                throw new System.Exception($"No intersection: inputs are probably wrong (start: {start}, direction: {direction})");
            }
            return intersection;
        }

        //Degenerate inputs are common in practice: a zero direction (Vector2.normalized returns zero for
        //anything shorter than 1e-5, so callers normalizing a near-zero delta hand us one) or a non-finite
        //start. Neither has a meaningful answer, so report failure instead of throwing on the caller's hot path.
        public static bool TryTileRayIntersection(Vector2 start, Vector2 direction, out Vector2 intersectionPoint)
        {
            //For SmallHexTiles
            const float tileW = HexMetrics.InnerRadius;
            const float tileH = HexMetrics.OuterRadius;

            intersectionPoint = start;
            if (!(direction.sqrMagnitude > 0f) || !IsFinite(start))
            {
                return false;
            }

            var tileCenter = SmallHexTile.FromPosition(start, 0).ToCenterPositionVector2();
            var _hexVertDirectionMultipliers = HexMetrics.VertPointyDirectionMultipliers2D;
            var v0 = tileCenter + new Vector2(_hexVertDirectionMultipliers[0].x * tileW, _hexVertDirectionMultipliers[0].y * tileH);
            var v1 = tileCenter + new Vector2(_hexVertDirectionMultipliers[1].x * tileW, _hexVertDirectionMultipliers[1].y * tileH);
            var v2 = tileCenter + new Vector2(_hexVertDirectionMultipliers[2].x * tileW, _hexVertDirectionMultipliers[2].y * tileH);
            var v3 = tileCenter + new Vector2(_hexVertDirectionMultipliers[3].x * tileW, _hexVertDirectionMultipliers[3].y * tileH);
            var v4 = tileCenter + new Vector2(_hexVertDirectionMultipliers[4].x * tileW, _hexVertDirectionMultipliers[4].y * tileH);
            var v5 = tileCenter + new Vector2(_hexVertDirectionMultipliers[5].x * tileW, _hexVertDirectionMultipliers[5].y * tileH);

            var end = start + direction * 100;
            Vector2 r;
            if (MathUtil.LineSegmentIntersection(start, end, v0, v1, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v1, v2, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v2, v3, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v3, v4, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v4, v5, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v5, v0, out r)) { intersectionPoint = r; return true; }

            //start is right on the edge of tile and failed to detect intersection points. sub a bit of direction to make it be inside the tile
            start -= direction.normalized * 0.1f;
            if (MathUtil.LineSegmentIntersection(start, end, v0, v1, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v1, v2, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v2, v3, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v3, v4, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v4, v5, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v5, v0, out r)) { intersectionPoint = r; return true; }

            //Applying and reverting the floating origin offset can shift start outside tileCenter's tile
            //altogether, which the step above can't walk back when the ray runs parallel to the edge we're
            //outside of. Half way to the center is inside the tile whichever edge we crossed.
            start = (start + tileCenter) * 0.5f;
            if (MathUtil.LineSegmentIntersection(start, end, v0, v1, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v1, v2, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v2, v3, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v3, v4, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v4, v5, out r)) { intersectionPoint = r; return true; }
            if (MathUtil.LineSegmentIntersection(start, end, v5, v0, out r)) { intersectionPoint = r; return true; }

            return false;
        }

        private static bool IsFinite(Vector2 v)
        {
            return !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.x) && !float.IsInfinity(v.y);
        }

        public static bool TileRayIntersection(Vector2 start, Vector2 end, SmallHexTile startTile, out Vector2 intersectionPoint)
        {
            //For SmallHexTiles
            var tileCenter = startTile.ToCenterPositionVector2();
            return MathUtil.HexTileRayIntersection(start, end, tileCenter, HexMetrics.InnerRadius, HexMetrics.OuterRadius, out intersectionPoint);
        }

        public static bool LargeTileRayIntersection(Vector2 start, Vector2 end, LargeHexTile startTile, out Vector2 intersectionPoint)
        {
            //For LargeHexTiles
            var tileCenter = startTile.ToCenterPosition2();
            return MathUtil.HexTileRayIntersection(start, end, tileCenter, HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius, out intersectionPoint);
        }

        public static (Vector2 point, float distance) NearestPointToLargeHexTileEdge(Vector2 p, LargeHexTile tile)
        {
            return MathUtil.NearestPointToHexTileEdge(p, tile.ToCenterPosition2(), HexMetrics.TerrainInnerRadius, HexMetrics.TerrainOuterRadius);
        }

        public static bool IsSlantedCorner(SmallHexTile coordinates)
        {
            if (coordinates.Coordinates.IsCorner())
            {
                var terrainCoordinates = coordinates.TerrainCoordinates();
                TerrainChunks.TryGetElevation(terrainCoordinates.Item1, out int elevation1);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item2, out int elevation2);
                TerrainChunks.TryGetElevation(terrainCoordinates.Item3, out int elevation3);
                return elevation1 != elevation2 || elevation1 != elevation3;
            }

            return false;
        }

        public void ChangeRadius(int radius)
        {
            if (_radius == radius)
            {
                return;
            }

            _radius = radius;
            _playModeHexTileTerrainBuilder?.ChangeRadius(radius);

            BuildWaterMesh();
            BuildLowDetailTerrainAndWaterMesh();
            RenderEntities();
        }

        public void ChangeOrigin(LargeHexTile newOrigin)
        {
            if (!SubscriptionQueries.IsWaitingOnSubscriptionUpdate)
            {
                MoveLowDetailAndWaterMeshes(newOrigin.ToCenterPosition());
                _playModeHexTileTerrainBuilder.ChangeOrigin(newOrigin);
            }
        }

        private void FloatingOriginManager_OnOriginShifted(Vector3 offsetDelta)
        {
            MoveLowDetailAndWaterMeshes(_waterMeshRenderer.transform.position + offsetDelta);
            _playModeHexTileTerrainBuilder.AddFloatingOriginOffset(offsetDelta);
        }

        private void EntityRadius_OnValueChanged(int newValue) => ChangeRadius(Mathf.Min(newValue + 10, 31)); //Cap this to 31 since we need FootprintTileState and LocationState for rendering the grass correctly and we only subscribe to a radius of 1 for these.

#if UNITY_EDITOR

        private void UpdateEntitiesElevation()
        {
            foreach (Transform child in _entityContainer.transform)
            {
                var position = child.position;

                var coords = HexCoordinates.FromPosition(position - transform.position.sX0Z(), Dimensions.CurrentDimensionId, true);
                var offsetCoordinates = coords.ToOffsetCoordinates();
                coords = HexCoordinates.FromOffsetCoordinates(offsetCoordinates.X + _hexTerrainData.Width / 2,
                                                              offsetCoordinates.Z + _hexTerrainData.Height / 2,
                                                              Dimensions.CurrentDimensionId);
                var elevation = _hexTerrainData.GetElevation(coords);

                position = new Vector3(position.x, elevation, position.z);
                child.position = position;
            }

            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(gameObject);
            }
        }

        public void Init_Editor(int radius)
        {
            _radius = radius;
            _worldSpaceSampling = true;
            _hexTileTerrain.SetActive(false);

            BuildWaterMesh();
            BuildLowDetailTerrainAndWaterMesh();
            SetupMaterials();
            RenderEntities();
        }

        public void ChangeData(HexTerrainData data)
        {
            if (_hexTerrainData == data)
            {
                return;
            }

            if (_hexTerrainData != null)
            {
                _hexTerrainData.OnElevationChange -= UpdateEntitiesElevation;
                _hexTerrainData.OnLayersDataChange -= SetTextureLayers;
                _hexTerrainData.OnLayersDataChange -= SetGlobalShaderVariables;
                _hexTerrainData.OnEntitiesDataChange -= RenderEntities;
            }

            _hexTerrainData = data;

            if (data == null)
            {
                SetMeshesEnabled(false);
                return;
            }

            SetWorldSpaceSampling();
            SetDataTextures();
            SetTextureLayers();
            SetGlobalShaderVariables();
            RenderEntities();
            SetMeshesEnabled(true);

            _hexTerrainData.OnElevationChange += UpdateEntitiesElevation;
            _hexTerrainData.OnLayersDataChange += SetTextureLayers;
            _hexTerrainData.OnLayersDataChange += SetGlobalShaderVariables;
            _hexTerrainData.OnEntitiesDataChange += RenderEntities;
        }

        public bool HasHexTileTerrainBeenBuilt()
        {
            return _editModeHexTileTerrainBuilder != null && _editModeHexTileTerrainBuilder.HasBeenBuilt;
        }

        public void BuildHexTileTerrain()
        {
            if (_editModeHexTileTerrainBuilder == null)
            {
#if GPU_INSTANCER
                var gpuInstancerPrefabManager = FindObjectOfType<GPUInstancerPrefabManager>();
                if (gpuInstancerPrefabManager == null)
                {
                    Debug.LogError($"Building the HexTerrain requires a {nameof(GPUInstancerPrefabManager)} in the scene.");
                    return;
                }
#else
                Object gpuInstancerPrefabManager = null;
                Debug.LogWarning("GPU Instancer is not installed: the edit-mode HexTerrain preview only renders in Play mode.");
#endif

                _editModeHexTileTerrainBuilder = new EditModeHexTileTerrainBuilder(TerrainInstanceRenderer.Create(gpuInstancerPrefabManager), _hexTileTerrain.transform, _fallbackHexTilePrefab, _hexTerrainData);
            }

            _hexTileTerrain.gameObject.SetActive(true);
            UnityEditor.EditorUtility.SetDirty(_hexTileTerrain);

            _editModeHexTileTerrainBuilder.Build(Radius);
        }

        public void DestroyHexTileTerrain()
        {
            _hexTileTerrain.gameObject.SetActive(false);
            UnityEditor.EditorUtility.SetDirty(_hexTileTerrain);

            if (_editModeHexTileTerrainBuilder != null)
            {
                _editModeHexTileTerrainBuilder.Destroy();
                return;
            }

            for (var i = _hexTileTerrain.transform.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(_hexTileTerrain.transform.GetChild(i).gameObject);
            }
        }

#endif
        #endregion
    }
}
