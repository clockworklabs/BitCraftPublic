using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using BitCraft.UI.Randy.WorldSpace;
using BitCraft.UI.Randy.WorldSpace.Views.WorldMap;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using EmpireState = BitCraft.Global.EmpireState;

namespace BitCraft
{
    public class GlobalWorldMapRenderer : MonoBehaviour
    {
        private readonly SemaphoreSlim _empireMapUpdateLock = new(1, 1);

        public static GlobalWorldMapRenderer Instance { get; private set; }

        /// <summary>
        /// Most recently processed terrain map payload.
        /// Collections may be released after texture upload to reduce memory.
        /// </summary>
        public GlobalTerrainMapData TerrainMapData { get; private set; }

        /// <summary>
        /// Land type texture for terrain (R=landType, G=elevation).
        /// </summary>
        public Texture2D TerrainLandTypeTexture => _terrainLandTypeTexture_Data;

        /// <summary>
        /// Current hex size in world units.
        /// </summary>
        public float CurrentHexSize { get; private set; }

        /// <summary>
        /// Current world offset for hex coordinate conversion.
        /// </summary>
        public Vector4 CurrentWorldOffset { get; private set; }

        private static readonly int BaseMapMaterialProperty = Shader.PropertyToID("_BaseMap");
        private static readonly int ExploredTextureMaterialProperty = Shader.PropertyToID("_ExploredTexture");
        private static readonly int BaseColorMaterialProperty = Shader.PropertyToID("_BaseColor");
        private static readonly int HexSizeProperty = Shader.PropertyToID("_HexSize");
        private static readonly int DataTextureProperty = Shader.PropertyToID("_DataTexture");
        private static readonly int SecondaryDataTextureProperty = Shader.PropertyToID("_SecondaryDataTexture");
        private static readonly int SliceCountProperty = Shader.PropertyToID("_SliceCount");
        private static readonly int WorldOffsetProperty = Shader.PropertyToID("_WorldOffset");
        private static readonly int FillOpacity = Shader.PropertyToID("_FillOpacity");
        private static readonly int EmpireIDLowTextureProperty = Shader.PropertyToID("_EmpireIDLowTex");
        private static readonly int EmpireIDHighTextureProperty = Shader.PropertyToID("_EmpireIDHighTex");
        private static readonly int LandTypeTextureProperty = Shader.PropertyToID("_LandTypeTex");
        private static readonly int EmpireIndexTextureProperty = Shader.PropertyToID("_EmpireIndexTex");
        private static readonly int UseIndexedEmpireTexturesProperty = Shader.PropertyToID("_UseIndexedEmpireTextures");
        private static readonly int EmpireLutCountProperty = Shader.PropertyToID("_EmpireLUTCount");

        #region Data

        public Renderer TerrainRend_Data;
        private Texture2D _terrainTexture_Data;
        private MaterialPropertyBlock _propertyBlockTerrain_Data;

        public Renderer ResourceRend_Data;
        private Texture2D _resourceTexture_Data;
        private MaterialPropertyBlock _propertyBlockResource_Data;
        public Texture2DArray ResourceIconTextureArray;

        public Renderer EmpireRend_Data;
        private Texture2D _empirePrimaryColorsTexture_Data;
        private Texture2D _empireSecondaryColorsTexture_Data;
        private Texture2D _empireIndexTexture_Data;
        private MaterialPropertyBlock _propertyBlockEmpire_Data;

        public Renderer ExploredRend;
        private MaterialPropertyBlock _propertyBlockExploredMapOverlay;

        [Tooltip("Optional chunk grid overlay renderer. Enable/disable via scene hierarchy.")]
        public Renderer ChunkGridRend;
        private MaterialPropertyBlock _propertyBlockChunkGrid;
        private static readonly int ChunkWidthProperty = Shader.PropertyToID("_ChunkWidth");
        private static readonly int ChunkHeightProperty = Shader.PropertyToID("_ChunkHeight");
        private static readonly int GridOffsetProperty = Shader.PropertyToID("_GridOffset");

        #endregion

        public event Action OnTerrainTextureUpdate;

        public Texture2D ExploredChunksTexture;
        private byte[] _exploredChunksPixels;
        [SerializeField] private float alphaFadeSpeed = 1f;
        private List<Coroutine> _fadeCoroutines;

        private bool _resourceMapVisible = true;
        [SerializeField] private float _resourceVisibilityZoomThreshold = 100f;

        public static Action OnEmpireMapLabelsUpdate;
        public List<EmpireClusterLabel> ClusterLabels = new();
        public Vector2 MinMaxZoomScale = Vector2.one;
        public AnimationCurve EmpireLabelScaleCurve;
        public AnimationCurve EmpireLabelOpacityCurve;
        public AnimationCurve EmpireLabelSpacingScaleCurve;
        public AnimationCurve EmpireTerritoryFillOpacityCurve;

        public float EmpireLabelFontSizeMultiplier_Line = .045f;
        public float EmpireLabelFontSpacingMultiplier_Line = .65f;

        public float EmpireLabelFontSizeMultiplier_TextPaths = .03f;
        public float EmpireLabelFontSpacingMultiplier_TextPaths = .8f;

        public AnimationCurve TextPathFontSizeMultiplierForWorldSizeCurve;
        public AnimationCurve TextPathFontSpacingMultiplierForWorldSizeCurve;

        public float MaxWorldSizeReference = 300f;
        public float EmpireLabelFontSizeMultiplier => UseEmpireLabelTextPaths
            ? TextPathFontSizeMultiplierForWorldSizeCurve.Evaluate(TerrainChunkState.MaxNumChunkWidth / MaxWorldSizeReference) * EmpireLabelFontSizeMultiplier_TextPaths
            : EmpireLabelFontSizeMultiplier_Line;

        public float EmpireLabelFontSpacingMultiplier => UseEmpireLabelTextPaths
            ? TextPathFontSpacingMultiplierForWorldSizeCurve.Evaluate(TerrainChunkState.MaxNumChunkWidth / MaxWorldSizeReference) * EmpireLabelFontSpacingMultiplier_TextPaths
            : EmpireLabelFontSpacingMultiplier_Line;

        public Vector2 WorldOffsetHexRadiusMultiplier = new Vector2(.75f, 1.5f);

        private Color32[] TerrainPixelArray;
        private Color32[] ResourcePixelArray;
        private Color32[] EmpirePrimaryPixelArray;
        private Color32[] EmpireSecondaryPixelArray;
        public int EmpireLabelPathSmoothingIterations = 2;
        public bool UseEmpireLabelTextPaths = true;

        private Texture2D _empireIDLowTexture_Data;
        private Texture2D _empireIDHighTexture_Data;
        private Texture2D _emptyMapDataTexture_Data;
        private Color32[] EmpireIDLowPixelArray;
        private Color32[] EmpireIDHighPixelArray;
        private byte[] EmpireIndexPackedPixelArray;
        private Color32[] EmpirePrimaryLookupPixelArray;
        private Color32[] EmpireSecondaryLookupPixelArray;

        private Texture2D _empireLandTypeTexture_Data;
        private Color32[] EmpireLandTypePixelArray;
        private byte[] EmpireLandTypePackedPixelArray;

        private Texture2D _terrainLandTypeTexture_Data;
        private Color32[] TerrainLandTypePixelArray;
        private byte[] TerrainLandTypePackedPixelArray;

        private byte[] ResourceIndexPixelArray;
        private static bool _hasLoggedRg16EmpireFallbackWarning;

        public static Action OnTransformUpdated;
        private DbConnection _explorationConnection;

        public void OnEnable()
        {
            FloatingOriginManager.OriginShifted += OnOriginShifted;
            _explorationConnection = SpacetimeService.conn;
            if (_explorationConnection != null)
            {
                _explorationConnection.Db.ExplorationChunksStateV2.OnUpdate += ExplorationChunksState_OnUpdate;
                if (ExploredChunksTexture != null)
                {
                    var es = _explorationConnection.Db.ExplorationChunksStateV2.EntityId.Find(Player.LocalEntityId);
                    if (es != null)
                    {
                        UpdateExploredChunks(es);
                    }
                }
            }
        }

        public void OnDisable()
        {
            FloatingOriginManager.OriginShifted -= OnOriginShifted;
            if (_explorationConnection != null)
            {
                _explorationConnection.Db.ExplorationChunksStateV2.OnUpdate -= ExplorationChunksState_OnUpdate;
                _explorationConnection = null;
            }
        }

        public void Init()
        {
            OnDisable();
            VerifyOrCreateExploredTexture();
            OnEnable();

            UserPrefs.ShowEmpireTerritory.ValueChanged -= OnShowEmpireChanged;
            UserPrefs.ShowEmpireTerritory.ValueChanged += OnShowEmpireChanged;
            EmpireRend_Data.enabled = UserPrefs.ShowEmpireTerritory;
        }

        public void Awake()
        {
            Instance = this;

            _fadeCoroutines = new List<Coroutine>();

            _propertyBlockTerrain_Data = new MaterialPropertyBlock();
            _propertyBlockResource_Data = new MaterialPropertyBlock();
            _propertyBlockEmpire_Data = new MaterialPropertyBlock();
            _propertyBlockExploredMapOverlay = new MaterialPropertyBlock();

            //scaling different from map parent, so unparent
            transform.SetParent(null);
        }

        private void OnShowEmpireChanged(bool newValue)
        {
            EmpireRend_Data.enabled = newValue;
        }

        private void DestroyTexture(Texture2D tex)
        {
            if (tex != null) Destroy(tex);
        }

        private void OnDestroy()
        {
            UserPrefs.ShowEmpireTerritory.ValueChanged -= OnShowEmpireChanged;
            if (Instance == this)
            {
                GlobalWorldMapDownloader.Stop();
                Instance = null;
            }

            DestroyTexture(ExploredChunksTexture);
            DestroyTexture(_terrainTexture_Data);
            DestroyTexture(_terrainLandTypeTexture_Data);
            DestroyTexture(_resourceTexture_Data);
            DestroyTexture(_empirePrimaryColorsTexture_Data);
            DestroyTexture(_empireSecondaryColorsTexture_Data);
            DestroyTexture(_empireIndexTexture_Data);
            DestroyTexture(_empireIDLowTexture_Data);
            DestroyTexture(_empireIDHighTexture_Data);
            DestroyTexture(_empireLandTypeTexture_Data);
            DestroyTexture(_emptyMapDataTexture_Data);
        }

        private void VerifyOrCreateExploredTexture()
        {
            if (ExploredChunksTexture != null) return;
            var textureWidth = TerrainChunkState.MaxNumChunkWidth;
            var textureHeight = TerrainChunkState.MaxNumChunkHeight;

            ExploredChunksTexture = new Texture2D(textureWidth, textureHeight, TextureFormat.R8, false, true, true)
            {
                anisoLevel = 1,
                filterMode = FilterMode.Point
            };
            _exploredChunksPixels = new byte[textureWidth * textureHeight];

            if (SpacetimeService.conn != null)
            {
                UpdateExploredChunks(SpacetimeService.conn.Db.ExplorationChunksStateV2.EntityId.Find(Player.LocalEntityId));
            }
        }

        private void OnOriginShifted(Vector3 offsetdelta)
        {
            // Debug.Log($"OnOriginShifted offset delta: {offsetdelta}");
            UpdateTransform();

        }

        public void UpdateTransform()
        {
            var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
            var width = 2f * HexMetrics.TerrainInnerRadius * worldChunkWidth * TerrainChunkState.Width;
            transform.localScale = new Vector3(width, width, width);

            UpdatePosition();

            // Update chunk grid overlay if assigned (child of this transform, inherits scale)
            if (ChunkGridRend != null)
            {
                _propertyBlockChunkGrid ??= new MaterialPropertyBlock();

                // Set chunk dimensions
                _propertyBlockChunkGrid.SetFloat(ChunkWidthProperty, HexMetrics.ChunkWidth);
                _propertyBlockChunkGrid.SetFloat(ChunkHeightProperty, HexMetrics.ChunkHeight);

                // Use the same world offset as terrain data for proper alignment
                _propertyBlockChunkGrid.SetVector(GridOffsetProperty, CurrentWorldOffset);

                ChunkGridRend.SetPropertyBlock(_propertyBlockChunkGrid);
            }

            OnTransformUpdated?.Invoke();
        }

        private void UpdatePosition()
        {
            var position = Vector3.zero;
            var scaleHalf = transform.localScale.x / 2f;
            position.x = FloatingOriginManager.Offset.Data.x + scaleHalf;
            position.z = FloatingOriginManager.Offset.Data.z + scaleHalf;
            transform.position = position;
        }

        private void ExplorationChunksState_OnUpdate(EventContext dbEvent, ExplorationChunksStateV2 oldValue, ExplorationChunksStateV2 newValue)
        {
            if (newValue.EntityId == Player.LocalEntityId && newValue.ExploredChunksCount > oldValue.ExploredChunksCount)
            {
                UpdateExploredChunks(newValue);
            }
        }

        private void UpdateExploredChunks(ExplorationChunksStateV2 exp)
        {
            if (exp == null || ExploredChunksTexture == null) return;
            foreach (var chunk in exp.ExploredChunks)
            {
                var index = ChunkCoordinatesToTextureIndex(chunk);
                _exploredChunksPixels[index] = 255;
            }

            ExploredChunksTexture.SetPixelData(_exploredChunksPixels, 0);
            ExploredChunksTexture.Apply(false, false);

            _propertyBlockExploredMapOverlay.SetTexture(ExploredTextureMaterialProperty, ExploredChunksTexture);
            ExploredRend.SetPropertyBlock(_propertyBlockExploredMapOverlay);

            OnTerrainTextureUpdate?.Invoke();
        }

        private int ChunkCoordinatesToTextureIndex(ChunkCoordinates chunk)
        {
            var index = chunk.Z * TerrainChunkState.MaxNumChunkWidth + chunk.X;
            return index;
        }

        public void SetResourceMapVisible(bool visible)
        {
            _resourceMapVisible = visible;

            foreach (var co in _fadeCoroutines)
            {
                if (co == null) continue;
                StopCoroutine(co);
            }
            _fadeCoroutines.Clear();

            var targetAlpha = visible ? 1f : 0f;
            _fadeCoroutines.Add(StartCoroutine(FadeAlphaCo(targetAlpha, ResourceRend_Data, _propertyBlockResource_Data)));
        }

        private IEnumerator FadeAlphaCo(float targetAlpha, Renderer rend, MaterialPropertyBlock materialPropertyBlock)
        {
            rend.GetPropertyBlock(materialPropertyBlock);
            var currentColor = materialPropertyBlock.GetColor(BaseColorMaterialProperty);
            var startAlpha = currentColor.a;

            var distance = Mathf.Abs(targetAlpha - startAlpha);
            if (distance < 0.001f) yield break;

            var duration = distance / alphaFadeSpeed;
            var time = 0f;

            while (time < duration)
            {
                time += Time.deltaTime;
                var t = Mathf.Clamp01(time / duration);
                var alpha = Mathf.Lerp(startAlpha, targetAlpha, t);
                currentColor.a = alpha;
                materialPropertyBlock.SetColor(BaseColorMaterialProperty, currentColor);
                rend.SetPropertyBlock(materialPropertyBlock);
                yield return null;
            }

            currentColor.a = targetAlpha;
            materialPropertyBlock.SetColor(BaseColorMaterialProperty, currentColor);
            rend.SetPropertyBlock(materialPropertyBlock);
        }

        public void HandleCameraZoom()
        {
            UpdateEmpireTerritoryFillOpacity();
            RefreshResourceMapVisibility();
        }

        private void UpdateEmpireTerritoryFillOpacity()
        {
            if (CameraController.Instance == null) return;

            _propertyBlockEmpire_Data.SetFloat(FillOpacity,
                EmpireTerritoryFillOpacityCurve.Evaluate(CameraController.Instance.MapZoom));
            EmpireRend_Data.SetPropertyBlock(_propertyBlockEmpire_Data);
        }

        public void RefreshResourceMapVisibility()
        {
            if (CameraController.Instance == null) return;

            var visible = CameraController.Instance.ShowingMap &&
                          CameraController.Instance.MapZoom < _resourceVisibilityZoomThreshold;
            if (_resourceMapVisible != visible)
            {
                SetResourceMapVisible(visible);
            }
        }

        #region Data


        public async Task UpdateTerrainMapData(GlobalTerrainMapData terrainMapData)
        {
            TerrainMapData = terrainMapData;
            var megaHexesPerChunk = terrainMapData.MegaHexesPerChunk;
            var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
            var megaHexWidth = worldChunkWidth * megaHexesPerChunk;
            const bool releaseCpuTextureCopies = true;
            const bool useCompactTextureFormats = true;
            var terrainLandTextureFormat = GetWorldMapTextureFormat(
                useCompactTextureFormats ? TextureFormat.RG16 : TextureFormat.RGBA32);
            var useCompactTerrainLand = terrainLandTextureFormat == TextureFormat.RG16;
            var terrainArraySize = megaHexWidth * megaHexWidth;
            var columnarColorValues = terrainMapData.HexColorArgbValues;
            var columnarLandTypes = terrainMapData.HexLandTypes;
            var columnarElevationBytes = terrainMapData.HexElevationNormalizedBytes;
            var hasColumnarHexes = columnarColorValues != null &&
                                   columnarLandTypes != null &&
                                   columnarElevationBytes != null &&
                                   columnarColorValues.Length == columnarLandTypes.Length &&
                                   columnarLandTypes.Length == columnarElevationBytes.Length &&
                                   terrainMapData.Hexes.Count == 0;
            var terrainHexCount = hasColumnarHexes ? columnarLandTypes.Length : terrainMapData.Hexes.Count;

            void ReadTerrainHex(int index, out ulong colorArgb, out byte landType, out byte elevationByte)
            {
                if (hasColumnarHexes)
                {
                    colorArgb = columnarColorValues[index];
                    landType = columnarLandTypes[index];
                    elevationByte = columnarElevationBytes[index];
                    return;
                }

                var hex = terrainMapData.Hexes[index];
                colorArgb = hex.Color;
                landType = hex.LandType;
                var e01 = Mathf.Clamp01(hex.ElevationNormalized);
                elevationByte = (byte)(e01 * 255f + 0.5f);
            }

            await Task.Run(() => //Update array off of main thread
            {
                if (TerrainPixelArray?.Length != terrainArraySize)
                {
                    TerrainPixelArray = new Color32[terrainArraySize];
                }

                if (useCompactTerrainLand)
                {
                    var packed = TerrainLandTypePackedPixelArray;
                    if (packed == null || packed.Length != terrainArraySize * 2)
                    {
                        packed = TerrainLandTypePackedPixelArray = new byte[terrainArraySize * 2];
                    }

                    for (var i = 0; i < terrainHexCount; i++)
                    {
                        ReadTerrainHex(i, out var colorArgb, out var lt, out var elevByte);

                        var p = i * 2;
                        packed[p] = lt;           // R
                        packed[p + 1] = elevByte; // G

                        //set color
                        var color = ((Color)colorArgb.ToColorARGB()).linear;
                        TerrainPixelArray[i] = color;
                    }
                }
                else
                {
                    var landTypePixels = TerrainLandTypePixelArray;
                    if (landTypePixels == null || landTypePixels.Length != terrainArraySize)
                    {
                        landTypePixels = TerrainLandTypePixelArray = new Color32[terrainArraySize];
                    }

                    for (var i = 0; i < terrainHexCount; i++)
                    {
                        ReadTerrainHex(i, out var colorArgb, out var lt, out var elevByte);

                        // R = landType, G = normalized elevation, B = unused, A = 255
                        landTypePixels[i] = new Color32(lt, elevByte, 0, 255);

                        //set color
                        var color = ((Color)colorArgb.ToColorARGB()).linear;
                        TerrainPixelArray[i] = color;
                    }
                }
            });

            if (this == null) return;

            var terrainColorTextureFormat = GetWorldMapTextureFormat(TextureFormat.RGBA32);
            if (ShouldRecreateWritableTexture(_terrainTexture_Data, megaHexWidth, megaHexWidth, terrainColorTextureFormat, releaseCpuTextureCopies))
            {
                if (_terrainTexture_Data != null)
                {
                    DestroyTexture(_terrainTexture_Data);
                }

                _terrainTexture_Data = new Texture2D(megaHexWidth, megaHexWidth, terrainColorTextureFormat, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            if (ShouldRecreateWritableTexture(_terrainLandTypeTexture_Data, megaHexWidth, megaHexWidth, terrainLandTextureFormat, releaseCpuTextureCopies))
            {
                if (_terrainLandTypeTexture_Data != null)
                    DestroyTexture(_terrainLandTypeTexture_Data);

                _terrainLandTypeTexture_Data = new Texture2D(megaHexWidth, megaHexWidth, terrainLandTextureFormat, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            _terrainTexture_Data.SetPixelData(TerrainPixelArray, 0);
            _terrainTexture_Data.Apply(false, releaseCpuTextureCopies);

            if (terrainLandTextureFormat == TextureFormat.RG16)
            {
                _terrainLandTypeTexture_Data.SetPixelData(TerrainLandTypePackedPixelArray, 0);
            }
            else
            {
                _terrainLandTypeTexture_Data.SetPixelData(TerrainLandTypePixelArray, 0);
            }
            _terrainLandTypeTexture_Data.Apply(false, releaseCpuTextureCopies);

            var hexSize = GetHexSizeWorld(megaHexesPerChunk);
            CurrentHexSize = hexSize;
            CurrentWorldOffset = GetWorldOffset(hexSize);

            // Assign properties to shader
            _propertyBlockTerrain_Data.SetTexture(DataTextureProperty, _terrainTexture_Data);
            _propertyBlockTerrain_Data.SetColor(BaseColorMaterialProperty, Color.white);
            _propertyBlockTerrain_Data.SetTexture(ExploredTextureMaterialProperty, ExploredChunksTexture);
            _propertyBlockTerrain_Data.SetFloat(HexSizeProperty, hexSize);
            _propertyBlockTerrain_Data.SetVector(WorldOffsetProperty, CurrentWorldOffset);
            _propertyBlockTerrain_Data.SetTexture(LandTypeTextureProperty, _terrainLandTypeTexture_Data);

            TerrainRend_Data.SetPropertyBlock(_propertyBlockTerrain_Data);

            //set explored hex size here
            _propertyBlockExploredMapOverlay.SetFloat(HexSizeProperty, hexSize);
            _propertyBlockExploredMapOverlay.SetVector(WorldOffsetProperty, GetWorldOffset(hexSize));
            ExploredRend.SetPropertyBlock(_propertyBlockExploredMapOverlay);

            if (useCompactTerrainLand)
            {
                TerrainLandTypePixelArray = null;
            }
            else
            {
                TerrainLandTypePackedPixelArray = null;
            }

            if (releaseCpuTextureCopies)
            {
                // Terrain/resource updates are infrequent; release staging arrays after upload to reduce managed memory.
                TerrainPixelArray = null;
                TerrainLandTypePixelArray = null;
                TerrainLandTypePackedPixelArray = null;
            }

            OnTerrainTextureUpdate?.Invoke();

            ReleaseTerrainMapLists(terrainMapData);
        }

        public async Task UpdateResourceMapData(GlobalResourceMapData resourceMapData)
        {
            var megaHexesPerChunk = resourceMapData.MegaHexesPerChunk;
            var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
            var megaHexWidth = worldChunkWidth * megaHexesPerChunk;
            var sliceCount = ResourceIconTextureArray.depth;
            const bool releaseCpuTextureCopies = true;
            const bool useCompactTextureFormats = true;
            var resourceTextureFormat = GetWorldMapTextureFormat(
                useCompactTextureFormats ? TextureFormat.R8 : TextureFormat.RGBA32);
            var useCompactResourceTexture = resourceTextureFormat == TextureFormat.R8;
            var resourceArraySize = megaHexWidth * megaHexWidth;
            var columnarBiomeCodes = resourceMapData.ResourceBiomeCodes;
            var hasColumnarResources = columnarBiomeCodes != null && resourceMapData.Resources.Count == 0;
            var resourceCount = hasColumnarResources ? columnarBiomeCodes.Length : resourceMapData.Resources.Count;

            await Task.Run(() => //Update array off of main thread
            {
                if (useCompactResourceTexture)
                {
                    var resourceBytes = ResourceIndexPixelArray;
                    if (resourceBytes == null || resourceBytes.Length != resourceArraySize)
                    {
                        resourceBytes = ResourceIndexPixelArray = new byte[resourceArraySize];
                    }

                    for (var i = 0; i < resourceCount; i++)
                    {
                        var biome = hasColumnarResources ? columnarBiomeCodes[i] : resourceMapData.Resources[i].Biome;
                        var normalized = sliceCount > 0 ? (float)biome / sliceCount : 0f;
                        resourceBytes[i] = (byte)Mathf.Clamp(Mathf.RoundToInt(normalized * 255f), 0, 255);
                    }
                }
                else
                {
                    var pixels = ResourcePixelArray;
                    if (pixels?.Length != resourceArraySize)
                    {
                        pixels = ResourcePixelArray = new Color32[resourceArraySize];
                    }

                    for (var i = 0; i < resourceCount; i++)
                    {
                        var biome = hasColumnarResources ? columnarBiomeCodes[i] : resourceMapData.Resources[i].Biome;

                        var normalized = (float)biome / sliceCount;
                        pixels[i] = new Color(normalized, 0, 0, 0);

                        // Debug.Log($"Biome at {i} is {biome} {(Biome)biome}");
                    }
                }
            });

            if (this == null) return;

            // Debug.Log($"Slice count {sliceCount}");
            // Debug.Log($"Mega hex width {megaHexWidth}, pixel length {pixels.Length}, texture size {resourceMapData.Resources.Count}");

            if (ShouldRecreateWritableTexture(_resourceTexture_Data, megaHexWidth, megaHexWidth, resourceTextureFormat, releaseCpuTextureCopies))
            {
                if (_resourceTexture_Data != null)
                {
                    DestroyTexture(_resourceTexture_Data);
                }

                _resourceTexture_Data = new Texture2D(megaHexWidth, megaHexWidth, resourceTextureFormat, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
            }

            if (resourceTextureFormat == TextureFormat.R8)
            {
                _resourceTexture_Data.SetPixelData(ResourceIndexPixelArray, 0);
            }
            else
            {
                _resourceTexture_Data.SetPixelData(ResourcePixelArray, 0);
            }
            _resourceTexture_Data.Apply(false, releaseCpuTextureCopies);

            var hexSize = GetHexSizeWorld(megaHexesPerChunk);

            // Assign properties to shader
            _propertyBlockResource_Data.SetTexture(DataTextureProperty, _resourceTexture_Data);

            var color = new Color(1, 1, 1, _resourceMapVisible ? 1 : 0);
            _propertyBlockResource_Data.SetColor(BaseColorMaterialProperty, color);

            _propertyBlockResource_Data.SetTexture(ExploredTextureMaterialProperty, ExploredChunksTexture);
            _propertyBlockResource_Data.SetFloat(HexSizeProperty, hexSize);
            _propertyBlockResource_Data.SetFloat(SliceCountProperty, sliceCount);
            _propertyBlockResource_Data.SetVector(WorldOffsetProperty, GetWorldOffset(hexSize));
            RefreshResourceMapVisibility();

            ResourceRend_Data.SetPropertyBlock(_propertyBlockResource_Data);

            if (useCompactResourceTexture)
            {
                ResourcePixelArray = null;
            }
            else
            {
                ResourceIndexPixelArray = null;
            }

            if (releaseCpuTextureCopies)
            {
                ResourcePixelArray = null;
                ResourceIndexPixelArray = null;
            }

            ReleaseResourceMapLists(resourceMapData);
        }

        public async Task<bool> UpdateEmpireMapData(GlobalEmpireMapData empireMapData, Global.DbConnection overrideConnection = null)
        {
            // Pixel staging arrays belong to this renderer and must not be overwritten mid-upload.
            await _empireMapUpdateLock.WaitAsync();
            try
            {
                if (this == null) return false;

                return await UpdateEmpireMapDataCore(empireMapData, overrideConnection);
            }
            finally
            {
                _empireMapUpdateLock.Release();
            }
        }

        private async Task<bool> UpdateEmpireMapDataCore(GlobalEmpireMapData empireMapData, Global.DbConnection overrideConnection)
        {
            var megaHexesPerChunk = empireMapData.MegaHexesPerChunk;
            var worldChunkWidth = TerrainChunkState.MaxNumChunkWidth;
            var megaHexWidth = worldChunkWidth * megaHexesPerChunk;
            var arraySize = megaHexWidth * megaHexWidth;
            var columnarEmpireIds = empireMapData.EmpireHexIds;
            var columnarEmpireLandTypes = empireMapData.EmpireHexLandTypes;
            var hasColumnarEmpireHexes = columnarEmpireIds != null &&
                                         columnarEmpireLandTypes != null &&
                                         columnarEmpireIds.Length == columnarEmpireLandTypes.Length &&
                                         empireMapData.EmpireHexes.Count == 0;
            var empireHexCount = hasColumnarEmpireHexes ? columnarEmpireIds.Length : empireMapData.EmpireHexes.Count;
            const bool useCompactTextureFormats = true;
            var empireLandTypeTextureFormat = GetWorldMapTextureFormat(
                useCompactTextureFormats ? TextureFormat.R8 : TextureFormat.RGBA32);
            var useCompactEmpireLandTypeTexture = empireLandTypeTextureFormat == TextureFormat.R8;
            var empireIndexTextureFormat = GetWorldMapTextureFormat(
                TextureFormat.RG16);
            var useIndexedEmpireTexture = empireIndexTextureFormat == TextureFormat.RG16;
            var rgbaTextureFormat = GetWorldMapTextureFormat(TextureFormat.RGBA32);
            var indexedEmpireLookupCount = 0;
            var indexedEmpireIndexOverflow = false;

            if (!useIndexedEmpireTexture && !_hasLoggedRg16EmpireFallbackWarning)
            {
                Log.Warning("[WorldMapMemory] RG16 is unavailable on this device; using compatibility empire ID textures.");
                _hasLoggedRg16EmpireFallbackWarning = true;
            }

            void ReadEmpireHex(int index, out ulong empireId, out byte landType)
            {
                if (hasColumnarEmpireHexes)
                {
                    empireId = columnarEmpireIds[index];
                    landType = columnarEmpireLandTypes[index];
                    return;
                }

                var empireHex = empireMapData.EmpireHexes[index];
                empireId = empireHex.EmpireId;
                landType = empireHex.LandType;
            }

            void ResolveEmpireColors(ulong empireId, out Color32 color1Argb, out Color32 color2Argb)
            {
                color1Argb = new Color32(0, 0, 0, 0);
                color2Argb = new Color32(0, 0, 0, 0);

#if UNITY_EDITOR
                if (overrideConnection != null && empireId > 0)
                {
                    var emblem = overrideConnection.Db.EmpireEmblemState.EntityId.Find(empireId);
                    if (emblem != null)
                    {
                        var c1 = overrideConnection.Db.EmpireColorDesc.Id.Find(emblem.Color1Id)?.ColorArgb;
                        var c2 = overrideConnection.Db.EmpireColorDesc.Id.Find(emblem.Color2Id)?.ColorArgb;
                        if (c1 != null && c2 != null)
                        {
                            color1Argb = c1.Value.ToColorARGB();
                            color2Argb = c2.Value.ToColorARGB();
                        }
                    }

                    return;
                }
#endif

                if (EmpireState.TryGet(empireId, out var state) && state.Emblem != null)
                {
                    var c1 = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(state.Emblem.Color1Id)?.ColorArgb;
                    var c2 = SpacetimeService.conn.Db.EmpireColorDesc.Id.Find(state.Emblem.Color2Id)?.ColorArgb;
                    if (c1 != null && c2 != null)
                    {
                        color1Argb = c1.Value.ToColorARGB();
                        color2Argb = c2.Value.ToColorARGB();
                    }

                    return;
                }

                if (empireId > 0)
                {
                    var hash = empireId * 2654435761ul;
                    var h = (float)((hash % 360ul) / 360.0);
                    var s = 0.6f + ((hash >> 10) % 40) / 100f;
                    var v = 0.7f + ((hash >> 20) % 30) / 100f;
                    var c1 = Color.HSVToRGB(h, s, v);
                    var c2 = Color.HSVToRGB((h + 0.1f) % 1f, s * 0.8f, v * 0.9f);
                    color1Argb = new Color32((byte)(c1.r * 255), (byte)(c1.g * 255), (byte)(c1.b * 255), 255);
                    color2Argb = new Color32((byte)(c2.r * 255), (byte)(c2.g * 255), (byte)(c2.b * 255), 255);
                }
            }

            var hasChanged = await Task.Run(() =>
            {
                var changed = false;

                var landTypePixels = EmpireLandTypePixelArray;
                var landTypePacked = EmpireLandTypePackedPixelArray;
                if (useCompactEmpireLandTypeTexture)
                {
                    if (landTypePacked == null || landTypePacked.Length != arraySize)
                    {
                        changed = true;
                        landTypePacked = EmpireLandTypePackedPixelArray = new byte[arraySize];
                    }
                }
                else if (landTypePixels == null || landTypePixels.Length != arraySize)
                {
                    changed = true;
                    landTypePixels = EmpireLandTypePixelArray = new Color32[arraySize];
                }

                if (useIndexedEmpireTexture)
                {
                    var indexPixels = EmpireIndexPackedPixelArray;
                    if (indexPixels == null || indexPixels.Length != arraySize * 2)
                    {
                        changed = true;
                        indexPixels = EmpireIndexPackedPixelArray = new byte[arraySize * 2];
                    }

                    var empireIdToIndex = new Dictionary<ulong, ushort>(256) { [0] = 0 };
                    var primaryLookupList = new List<Color32>(256) { new Color32(0, 0, 0, 0) };
                    var secondaryLookupList = new List<Color32>(256) { new Color32(0, 0, 0, 0) };

                    for (var i = 0; i < empireHexCount; i++)
                    {
                        ReadEmpireHex(i, out var empireId, out var landTypeCode);
                        if (!empireIdToIndex.TryGetValue(empireId, out var empireIndex))
                        {
                            if (primaryLookupList.Count > ushort.MaxValue)
                            {
                                indexedEmpireIndexOverflow = true;
                                empireIndex = 0;
                            }
                            else
                            {
                                ResolveEmpireColors(empireId, out var color1Argb, out var color2Argb);
                                empireIndex = (ushort)primaryLookupList.Count;
                                empireIdToIndex[empireId] = empireIndex;
                                primaryLookupList.Add(color1Argb);
                                secondaryLookupList.Add(color2Argb);
                            }
                        }

                        var pixelOffset = i * 2;
                        var lowByte = (byte)(empireIndex & 0xFF);
                        var highByte = (byte)((empireIndex >> 8) & 0xFF);
                        if (indexPixels[pixelOffset] != lowByte || indexPixels[pixelOffset + 1] != highByte)
                        {
                            changed = true;
                        }

                        indexPixels[pixelOffset] = lowByte;
                        indexPixels[pixelOffset + 1] = highByte;

                        if (useCompactEmpireLandTypeTexture)
                        {
                            if (landTypePacked[i] != landTypeCode)
                            {
                                changed = true;
                            }

                            landTypePacked[i] = landTypeCode;
                        }
                        else
                        {
                            var landCol = new Color32(landTypeCode, 0, 0, 255);
                            if (!ColorIsEqual(landTypePixels[i], landCol))
                            {
                                changed = true;
                            }

                            landTypePixels[i] = landCol;
                        }
                    }

                    var lookupCount = primaryLookupList.Count;
                    indexedEmpireLookupCount = lookupCount;

                    var primaryLookupPixels = EmpirePrimaryLookupPixelArray;
                    var secondaryLookupPixels = EmpireSecondaryLookupPixelArray;
                    if (primaryLookupPixels == null || primaryLookupPixels.Length != lookupCount)
                    {
                        changed = true;
                        primaryLookupPixels = EmpirePrimaryLookupPixelArray = new Color32[lookupCount];
                    }

                    if (secondaryLookupPixels == null || secondaryLookupPixels.Length != lookupCount)
                    {
                        changed = true;
                        secondaryLookupPixels = EmpireSecondaryLookupPixelArray = new Color32[lookupCount];
                    }

                    for (var i = 0; i < lookupCount; i++)
                    {
                        var primaryColor = primaryLookupList[i];
                        var secondaryColor = secondaryLookupList[i];
                        if (!ColorIsEqual(primaryLookupPixels[i], primaryColor) || !ColorIsEqual(secondaryLookupPixels[i], secondaryColor))
                        {
                            changed = true;
                        }

                        primaryLookupPixels[i] = primaryColor;
                        secondaryLookupPixels[i] = secondaryColor;
                    }
                }
                else
                {
                    var primaryPixels = EmpirePrimaryPixelArray;
                    var secondaryPixels = EmpireSecondaryPixelArray;
                    var lowIdPixels = EmpireIDLowPixelArray;
                    var highIdPixels = EmpireIDHighPixelArray;
                    if (primaryPixels == null || primaryPixels.Length != arraySize)
                    {
                        changed = true;
                        primaryPixels = EmpirePrimaryPixelArray = new Color32[arraySize];
                        secondaryPixels = EmpireSecondaryPixelArray = new Color32[arraySize];
                        lowIdPixels = EmpireIDLowPixelArray = new Color32[arraySize];
                        highIdPixels = EmpireIDHighPixelArray = new Color32[arraySize];
                    }

                    for (var i = 0; i < empireHexCount; i++)
                    {
                        ReadEmpireHex(i, out var empireId, out var landTypeCode);
                        ResolveEmpireColors(empireId, out var color1Argb, out var color2Argb);

                        var id = empireId;
                        var low = (uint)(id & 0xFFFFFFFF);
                        var high = (uint)(id >> 32);
                        var lowCol = new Color32(
                            (byte)(low & 0xFF),
                            (byte)((low >> 8) & 0xFF),
                            (byte)((low >> 16) & 0xFF),
                            (byte)((low >> 24) & 0xFF));
                        var highCol = new Color32(
                            (byte)(high & 0xFF),
                            (byte)((high >> 8) & 0xFF),
                            (byte)((high >> 16) & 0xFF),
                            (byte)((high >> 24) & 0xFF));

                        if (!ColorIsEqual(primaryPixels[i], color1Argb) ||
                            !ColorIsEqual(secondaryPixels[i], color2Argb) ||
                            !ColorIsEqual(lowIdPixels[i], lowCol) ||
                            !ColorIsEqual(highIdPixels[i], highCol))
                        {
                            changed = true;
                        }

                        if (useCompactEmpireLandTypeTexture)
                        {
                            if (landTypePacked[i] != landTypeCode)
                            {
                                changed = true;
                            }

                            landTypePacked[i] = landTypeCode;
                        }
                        else
                        {
                            var landCol = new Color32(landTypeCode, 0, 0, 255);
                            if (!ColorIsEqual(landTypePixels[i], landCol))
                            {
                                changed = true;
                            }

                            landTypePixels[i] = landCol;
                        }

                        primaryPixels[i] = color1Argb;
                        secondaryPixels[i] = color2Argb;
                        lowIdPixels[i] = lowCol;
                        highIdPixels[i] = highCol;
                    }
                }

                return changed;
            });

            if (this == null) return false;

            if (indexedEmpireIndexOverflow)
            {
                Log.Warning("[WorldMapMemory] Empire index LUT exceeded 65,535 entries; overflowing empires are rendered as unclaimed.");
            }

            if (hasChanged)
            {
                // Only references to existing staging arrays are stored here; no pixel buffers are copied.
                var lookupWidth = Math.Max(1, indexedEmpireLookupCount);
                var uploads = useIndexedEmpireTexture
                    ? new[]
                    {
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, empireLandTypeTextureFormat,
                            useCompactEmpireLandTypeTexture ? (Array)EmpireLandTypePackedPixelArray : EmpireLandTypePixelArray),
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, empireIndexTextureFormat,
                            EmpireIndexPackedPixelArray),
                        new EmpireTextureUpload(lookupWidth, 1, rgbaTextureFormat,
                            EmpirePrimaryLookupPixelArray),
                        new EmpireTextureUpload(lookupWidth, 1, rgbaTextureFormat,
                            EmpireSecondaryLookupPixelArray)
                    }
                    : new[]
                    {
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, empireLandTypeTextureFormat,
                            useCompactEmpireLandTypeTexture ? (Array)EmpireLandTypePackedPixelArray : EmpireLandTypePixelArray),
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, rgbaTextureFormat,
                            EmpirePrimaryPixelArray),
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, rgbaTextureFormat,
                            EmpireSecondaryPixelArray),
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, rgbaTextureFormat,
                            EmpireIDLowPixelArray),
                        new EmpireTextureUpload(megaHexWidth, megaHexWidth, rgbaTextureFormat,
                            EmpireIDHighPixelArray)
                    };

                var committed = false;
                try
                {
                    if (!await PrepareEmpireTextures(uploads)) return false;

                    var landTypeTexture = uploads[0].Texture;
                    var indexTexture = useIndexedEmpireTexture ? uploads[1].Texture : null;
                    var primaryTexture = uploads[useIndexedEmpireTexture ? 2 : 1].Texture;
                    var secondaryTexture = uploads[useIndexedEmpireTexture ? 3 : 2].Texture;
                    var lowIdTexture = useIndexedEmpireTexture ? null : uploads[3].Texture;
                    var highIdTexture = useIndexedEmpireTexture ? null : uploads[4].Texture;

                    var hexSize = GetHexSizeWorld(megaHexesPerChunk);
                    _propertyBlockEmpire_Data.SetTexture(DataTextureProperty, primaryTexture);
                    _propertyBlockEmpire_Data.SetTexture(SecondaryDataTextureProperty, secondaryTexture);
                    _propertyBlockEmpire_Data.SetTexture(EmpireIDLowTextureProperty, lowIdTexture ?? GetOrCreateEmptyMapDataTexture());
                    _propertyBlockEmpire_Data.SetTexture(EmpireIDHighTextureProperty, highIdTexture ?? GetOrCreateEmptyMapDataTexture());
                    _propertyBlockEmpire_Data.SetTexture(EmpireIndexTextureProperty, indexTexture ?? GetOrCreateEmptyMapDataTexture());
                    _propertyBlockEmpire_Data.SetFloat(UseIndexedEmpireTexturesProperty, useIndexedEmpireTexture ? 1f : 0f);
                    _propertyBlockEmpire_Data.SetFloat(EmpireLutCountProperty, indexedEmpireLookupCount);
                    _propertyBlockEmpire_Data.SetColor(BaseColorMaterialProperty, Color.white);
                    _propertyBlockEmpire_Data.SetFloat(HexSizeProperty, hexSize);
                    _propertyBlockEmpire_Data.SetVector(WorldOffsetProperty, GetWorldOffset(hexSize));
                    _propertyBlockEmpire_Data.SetTexture(LandTypeTextureProperty, landTypeTexture);

                    EmpireRend_Data.SetPropertyBlock(_propertyBlockEmpire_Data);

                    // Keep the old (GPU-only) set visible until every replacement is uploaded.
                    DestroyTexture(_empireLandTypeTexture_Data);
                    DestroyTexture(_empireIndexTexture_Data);
                    DestroyTexture(_empirePrimaryColorsTexture_Data);
                    DestroyTexture(_empireSecondaryColorsTexture_Data);
                    DestroyTexture(_empireIDLowTexture_Data);
                    DestroyTexture(_empireIDHighTexture_Data);
                    _empireLandTypeTexture_Data = landTypeTexture;
                    _empireIndexTexture_Data = indexTexture;
                    _empirePrimaryColorsTexture_Data = primaryTexture;
                    _empireSecondaryColorsTexture_Data = secondaryTexture;
                    _empireIDLowTexture_Data = lowIdTexture;
                    _empireIDHighTexture_Data = highIdTexture;
                    committed = true;
                }
                finally
                {
                    if (!committed)
                    {
                        foreach (var upload in uploads)
                        {
                            DestroyTexture(upload.Texture);
                        }
                    }
                }
            }

            UpdateMapDataLabels(empireMapData);

            ReleaseEmpireMapLists(empireMapData);

            if (useCompactEmpireLandTypeTexture)
            {
                EmpireLandTypePixelArray = null;
            }
            else
            {
                EmpireLandTypePackedPixelArray = null;
            }

            EmpirePrimaryPixelArray = null;
            EmpireSecondaryPixelArray = null;
            EmpireIDLowPixelArray = null;
            EmpireIDHighPixelArray = null;
            EmpireIndexPackedPixelArray = null;
            EmpirePrimaryLookupPixelArray = null;
            EmpireSecondaryLookupPixelArray = null;

            return hasChanged;
        }
        private sealed class EmpireTextureUpload
        {
            public readonly int Width;
            public readonly int Height;
            public readonly TextureFormat Format;
            public readonly Array Pixels;
            public Texture2D Texture;

            public EmpireTextureUpload(int width, int height, TextureFormat format, Array pixels)
            {
                Width = width;
                Height = height;
                Format = format;
                Pixels = pixels;
            }
        }

        private async Task<bool> WaitForNextEmpireTextureFrame()
        {
            var frame = Time.frameCount;
            do
            {
                await Task.Yield();
                if (this == null || EmpireRend_Data == null) return false;
                // Editor authoring tools also call this outside Play mode, when frameCount can stop.
            } while (Application.isPlaying && Time.frameCount == frame);

            return true;
        }

        private async Task<bool> PrepareEmpireTextures(EmpireTextureUpload[] uploads)
        {
            foreach (var upload in uploads)
            {
                if (!await WaitForNextEmpireTextureFrame()) return false;

                upload.Texture = new Texture2D(upload.Width, upload.Height, upload.Format, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                if (!await WaitForNextEmpireTextureFrame()) return false;

                if (upload.Pixels is byte[] packedPixels)
                {
                    upload.Texture.SetPixelData(packedPixels, 0);
                }
                else
                {
                    upload.Texture.SetPixelData((Color32[])upload.Pixels, 0);
                }

                // Release this CPU copy before creating the next writable texture.
                upload.Texture.Apply(false, true);
            }

            // Keep material binding and label generation out of the final upload frame.
            return await WaitForNextEmpireTextureFrame();
        }

        private static void ReleaseTerrainMapLists(GlobalTerrainMapData terrainMapData)
        {
            if (terrainMapData == null)
            {
                return;
            }

            if (terrainMapData.Hexes != null)
            {
                terrainMapData.Hexes.Clear();
                terrainMapData.Hexes.TrimExcess();
            }

            terrainMapData.HexColorArgbValues = null;
            terrainMapData.HexLandTypes = null;
            terrainMapData.HexElevationNormalizedBytes = null;
        }

        private static void ReleaseResourceMapLists(GlobalResourceMapData resourceMapData)
        {
            if (resourceMapData == null)
            {
                return;
            }

            if (resourceMapData.Resources != null)
            {
                resourceMapData.Resources.Clear();
                resourceMapData.Resources.TrimExcess();
            }

            resourceMapData.ResourceBiomeCodes = null;
        }

        private static void ReleaseEmpireMapLists(GlobalEmpireMapData empireMapData)
        {
            if (empireMapData == null)
            {
                return;
            }

            if (empireMapData.EmpireHexes != null)
            {
                empireMapData.EmpireHexes.Clear();
                empireMapData.EmpireHexes.TrimExcess();
            }

            empireMapData.EmpireHexIds = null;
            empireMapData.EmpireHexLandTypes = null;

            if (empireMapData.EmpireClusters != null)
            {
                empireMapData.EmpireClusters.Clear();
                empireMapData.EmpireClusters.TrimExcess();
            }
        }

        public void UpdateMapDataLabels(GlobalEmpireMapData empireMapData)
        {
            ClusterLabels.Clear();
            foreach (var cluster in empireMapData.EmpireClusters)
            {
                if (!EmpireState.TryGet(cluster.EmpireId, out var empireState)) continue;

                var charPoints = EmpireLabelUtilities.GenerateCurvedLabelPoints(
                    cluster.PathPoints,
                    empireState.Name,
                    cluster.FontSpacing,
                    GetEmpireLabelFontSpacingScale(0),
                    EmpireLabelPathSmoothingIterations);

                ClusterLabels.Add(new EmpireClusterLabel(cluster, empireState, empireMapData.TextStrokeWidth,
                    cluster.FontSize,
                    cluster.FontSpacing, cluster.PathPoints, charPoints));
            }

            OnEmpireMapLabelsUpdate?.Invoke();
        }

        #endregion

        public static bool ColorIsEqual(Color32 c1, Color32 other)
        {
            return c1.r == other.r && c1.g == other.g && c1.b == other.b && c1.a == other.a;
        }

        public float GetEmpireLabelScale(float zoomT)
        {
            return EmpireLabelScaleCurve.Evaluate(zoomT) * EmpireLabelFontSizeMultiplier;
        }

        public float GetEmpireLabelFontSpacingScale(float zoomT)
        {
            return EmpireLabelSpacingScaleCurve.Evaluate(zoomT) * EmpireLabelFontSpacingMultiplier;
        }

        public float GetEmpireLabelOpacity(float zoomT)
        {
            return EmpireLabelOpacityCurve.Evaluate(zoomT);
        }

        private Vector4 GetWorldOffset(float hexSize)
        {
            var hexRadius = hexSize / 2f;
            return new Vector4(hexRadius * WorldOffsetHexRadiusMultiplier.x,
                hexRadius * WorldOffsetHexRadiusMultiplier.y);
        }

        private float GetHexSizeWorld(int megaHexesPerChunk)
        {
            return 10 * ((float)TerrainChunkState.Width / megaHexesPerChunk);
        }

        private static bool ShouldRecreateWritableTexture(
            Texture2D texture,
            int width,
            int height,
            TextureFormat expectedFormat,
            bool releaseCpuCopiesEnabled)
        {
            if (texture == null)
            {
                return true;
            }

            if (texture.width != width || texture.height != height)
            {
                return true;
            }

            if (texture.format != expectedFormat)
            {
                return true;
            }

            // If CPU copies were released previously, the texture becomes non-readable and must be recreated before SetPixelData.
            return releaseCpuCopiesEnabled && !texture.isReadable;
        }

        private Texture2D GetOrCreateEmptyMapDataTexture()
        {
            if (_emptyMapDataTexture_Data != null)
            {
                return _emptyMapDataTexture_Data;
            }

            _emptyMapDataTexture_Data = new Texture2D(1, 1, TextureFormat.RGBA32, false, true)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            _emptyMapDataTexture_Data.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
            _emptyMapDataTexture_Data.Apply(false, true);
            return _emptyMapDataTexture_Data;
        }

        private static TextureFormat GetWorldMapTextureFormat(TextureFormat preferredFormat)
        {
            if (SystemInfo.SupportsTextureFormat(preferredFormat))
            {
                return preferredFormat;
            }

            if (preferredFormat != TextureFormat.RGBA32)
            {
                Log.Warning($"[WorldMapMemory] Texture format {preferredFormat} unsupported on this device; falling back to RGBA32.");
                return TextureFormat.RGBA32;
            }

            return preferredFormat;
        }
    }
}