using UnityEngine;
using System;
using System.Linq;
using BitCraft.VFX;
#if GPU_INSTANCER
using GPUInstancer;
#endif
using Sirenix.OdinInspector;
using Random = UnityEngine.Random;
using BitCraft.StaticData;

namespace BitCraft.Tools
{
    [CreateAssetMenu(fileName = "hexterraintexture", menuName = "BitCraft/Hex Terrain Layer")]
    public class HexTerrainLayer : ScriptableObject
    {
        [Serializable]
        public class FogSettings
        {
            public Color ambient;
            public Texture2D dayRamp;
            public Texture2D nightRamp;

            public float intensity;
            [Tooltip("Absolute value for fog start distance from camera")]
            public int startFogDistance;
            [Tooltip("Percentage of the draw distance to end the fog"), Range(0f, 1f)]
            public float endFogRatio = 1f;
            public Vector2 fogHeight;
            public float skyboxIntensity;
            public float directionalIntensity;
            public Color directionalColor;
            public float noiseIntensity;
        }

        [Serializable]
        public class GrassSettings
        {
#if GPU_INSTANCER
            [Tooltip("Spawn instance prefab")]
            public GPUInstancerPrefab prefab;
#endif
            [Tooltip("Minimum scale")]
            public Vector3 minScale = Vector3.one;
            [Tooltip("Maximum scale")]
            public Vector3 maxScale = Vector3.one;
            [Tooltip("All axises are scaled identically")]
            public bool useLinearScale;
            [Tooltip("Density (min,max) within a terrain tile")]
            public Vector2 density;
            [Tooltip("Radius for each instance used for obstacle detection")]
            public float instanceRadius = 1.25f;
        }

        [Serializable]
        public class VfxSettings
        {
            [Tooltip("Link to VFXLibrary entries")]
            public VfxReference vfxId;
            [Tooltip("Chances for the generator to spawn on a terrain tile each time the tile is polled"), Range(0f, 1f)]
            public float density;
            [Tooltip("Min/Max time before recycling the vfx")]
            public Vector2 despawnTime;
            public bool rotateTowardsWind;
        }

        [Serializable]
        public class ElevationBasedHexTileTemplates
        {
            public Vector2Int ElevationRange => _elevationRange;
            public Wetness Wetness => _wetness;
            public HexTileTemplateBySpawnProbability[] HexTileTemplates => _hexTileTemplates;

            public int HexTileTemplatesTotalSpawnProbability
            {
                get
                {
                    if (_hexTileTemplatesTotalSpawnProbability == 0 && _hexTileTemplates != null)
                    {
                        _hexTileTemplatesTotalSpawnProbability = _hexTileTemplates.Sum(x => x.SpawnProbability);
                    }

                    return _hexTileTemplatesTotalSpawnProbability;
                }
            }

            [NonSerialized]
            private int _hexTileTemplatesTotalSpawnProbability;

            #region SerializeFields

            [SerializeField, MinMaxSlider(short.MinValue, short.MaxValue, true)]
            private Vector2Int _elevationRange;

            [SerializeField, EnumToggleButtons]
            private Wetness _wetness = Wetness.Dry | Wetness.Arid | Wetness.Moist | Wetness.Wet;

            [SerializeField, LabelText("HexTile templates")]
            private HexTileTemplateBySpawnProbability[] _hexTileTemplates;

            #endregion

            #region Private Methods

            private string GetName()
            {
                var wetness = _wetness == 0 ? "None" : _wetness.ToString();
                return $"{_elevationRange.x} to {_elevationRange.y} {wetness}";
            }

            #endregion
        }

        [Serializable]
        public class HeightBasedHexTileTemplates
        {
            public Vector2Int HeightRange => _heightRange;
            public Wetness Wetness => _wetness;
            public HexTileTemplateBySpawnProbability[] HexTileTemplates => _hexTileTemplates;

            public int HexTileTemplatesTotalSpawnProbability
            {
                get
                {
                    if (_hexTileTemplatesTotalSpawnProbability == 0 && _hexTileTemplates != null)
                    {
                        _hexTileTemplatesTotalSpawnProbability = _hexTileTemplates.Sum(x => x.SpawnProbability);
                    }

                    return _hexTileTemplatesTotalSpawnProbability;
                }
            }

            [NonSerialized]
            private int _hexTileTemplatesTotalSpawnProbability;

            #region SerializeFields

            [SerializeField, MinMaxSlider(1, short.MaxValue, true)]
            private Vector2Int _heightRange = Vector2Int.one;

            [SerializeField, EnumToggleButtons]
            private Wetness _wetness = Wetness.Dry | Wetness.Arid | Wetness.Moist | Wetness.Wet;

            [SerializeField, LabelText("HexTile templates")]
            private HexTileTemplateBySpawnProbability[] _hexTileTemplates;

            #endregion

            #region Private Methods

            private string GetName()
            {
                var wetness = _wetness == 0 ? "None" : _wetness.ToString();
                return $"{_heightRange.x}-{_heightRange.y} {wetness}";
            }

            #endregion
        }

        [Serializable]
        public class HexTileTemplateBySpawnProbability
        {
            [field: SerializeField, Range(1, 100)]
            public int SpawnProbability { get; private set; } = 100;

            [field: SerializeField]
            public HexTileTemplate HexTileTemplate { get; private set; }
        }

        [Flags]
        public enum Wetness
        {
            Dry = 1,
            Arid = 2,
            Moist = 4,
            Wet = 8,
        }

        [SerializeField]
        private Texture2D diffuse;

        [SerializeField]
        private Texture2D normalMap;

        [SerializeField]
        [Range(0f, 1f)]
        private float normalStrength;

        [SerializeField]
        [Range(0.1f, 10f)]
        private float scale;

        [SerializeField]
        private Texture2D diffuse2;

        [SerializeField]
        private Texture2D normalMap2;

        [SerializeField]
        [Range(0f, 1f)]
        private float normalStrength2;

        [SerializeField]
        [Range(0.1f, 10f)]
        private float scale2;

        [SerializeField]
        [Range(0f, 1f)]
        private float noiseStrength;

        [SerializeField]
        [Range(0f, 100f)]
        private float noiseScale;

        [SerializeField]
        private Gradient _mapColor;

        [SerializeField]
        private FogSettings _fogSettings;

        [SerializeField]
        private GrassSettings[] _grassSettings;

        [SerializeField]
        private VfxSettings[] _vfxSettings;

        [SerializeField, PreviewField, AssetsOnly]
        private Texture2D _wetnessMap;

        [SerializeField, LabelText("Tiling"), MinValue(0.01d)]
        private Vector2 _wetnessMapTiling = Vector2.one;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "GetName"), LabelText("Elevation-based HexTile templates")]
        private ElevationBasedHexTileTemplates[] _elevationBasedHexTileTemplates;

        [SerializeField, ListDrawerSettings(ListElementLabelName = "GetName"), LabelText("Height-based HexTile templates")]
        private HeightBasedHexTileTemplates[] _heightBasedHexTileTemplates;

        private Color[] _wetnessMapPixels;

        public FogSettings Fog { get { return _fogSettings; } }
        public Gradient MapColor { get { return _mapColor; } }

        public GrassSettings[] Grass { get { return _grassSettings; } }

        public VfxSettings[] Vfx { get { return _vfxSettings; } }

        public int GrassDensity => Mathf.CeilToInt(Grass?.Sum(g => g.density.y) ?? 0);

        [NonSerialized]
        private int _heightBasedHexTileTemplatesTotalSpawnProbability;

        private void Awake()
        {
            if (_wetnessMap != null)
            {
                _wetnessMapPixels = _wetnessMap.GetPixels();
            }
        }

        private void OnValidate()
        {
            _wetnessMapPixels = _wetnessMap != null ? _wetnessMap.GetPixels() : null;
        }

        public static Texture2DArray DiffuseTextureArray(HexTerrainLayer[] layers, bool other = false)
        {
            if (layers == null || layers.Length == 0)
            {
                return null;
            }

            if (layers[0] == null)
            {
                return null;
            }

            var t = other ? layers[0].diffuse2 : layers[0].diffuse;
            if (t == null)
            {
                return null;
            }

            var textureArray = new Texture2DArray(t.width, t.height, layers.Length, t.format, t.mipmapCount > 1)
            {
                anisoLevel = t.anisoLevel,
                filterMode = t.filterMode,
                wrapMode = t.wrapMode
            };

            bool useCpuCopy = SystemInfo.copyTextureSupport == UnityEngine.Rendering.CopyTextureSupport.None;
            if (!useCpuCopy)
            {
                // Discard CPU storage before GPU copies. Applying afterwards would overwrite
                // the copied slices with stale CPU data.
                textureArray.Apply(false, true);
            }

            for (int i = 0, n = layers.Length; i < n; i++)
            {
                for (int j = 0, m = t.mipmapCount; j < m; j++)
                {
                    if (layers[i] == null)
                    {
                        continue;
                    }

                    var diffuse = other ? layers[i].diffuse2 : layers[i].diffuse;
                    if (diffuse != null)
                    {
                        if (useCpuCopy)
                        {
                            Color[] pixelBuffer = diffuse.GetPixels(j);
                            textureArray.SetPixels(pixelBuffer, i, j);
                        }
                        else
                        {
                            Graphics.CopyTexture(diffuse, 0, j, textureArray, i, j);
                        }
                    }
                }
            }

            if (useCpuCopy)
            {
                // Every mip was populated above; preserve it instead of regenerating mipmaps.
                textureArray.Apply(false, true);
            }
            return textureArray;
        }

        public static Texture2DArray NormalMapArray(HexTerrainLayer[] layers, bool other = false)
        {
            if (layers == null || layers.Length == 0)
            {
                return null;
            }

            if (layers[0] == null)
            {
                return null;
            }

            var t = other ? layers[0].normalMap2 : layers[0].normalMap;
            if (t == null)
            {
                return null;
            }

            var textureArray = new Texture2DArray(t.width, t.height, layers.Length, t.format, t.mipmapCount > 1)
            {
                anisoLevel = t.anisoLevel,
                filterMode = t.filterMode,
                wrapMode = t.wrapMode
            };

            bool useCpuCopy = SystemInfo.copyTextureSupport == UnityEngine.Rendering.CopyTextureSupport.None;
            if (!useCpuCopy)
            {
                // Discard CPU storage before GPU copies. Applying afterwards would overwrite
                // the copied slices with stale CPU data.
                textureArray.Apply(false, true);
            }

            for (int i = 0, n = layers.Length; i < n; i++)
            {
                for (int j = 0, m = t.mipmapCount; j < m; j++)
                {
                    if (layers[i] == null)
                    {
                        continue;
                    }

                    var normalMap = other ? layers[i].normalMap2 : layers[i].normalMap;
                    if (normalMap != null)
                    {
                        if (useCpuCopy)
                        {
                            Color[] pixelBuffer = normalMap.GetPixels(j);
                            textureArray.SetPixels(pixelBuffer, i, j);
                        }
                        else
                        {
                            Graphics.CopyTexture(normalMap, 0, j, textureArray, i, j);
                        }
                    }
                }
            }

            if (useCpuCopy)
            {
                // Every mip was populated above; preserve it instead of regenerating mipmaps.
                textureArray.Apply(false, true);
            }
            return textureArray;
        }

        private static byte ParameterValue(HexTerrainLayer layer, int index)
        {
            if (index == 0 || index == 1) // scale
            {
                var scale = index == 0 ? layer.scale : layer.scale2;

                // Encoding:
                // float value between 0.1 and 10 in 0.1 increementes maps to 1 - 100
                var encoded = Mathf.FloorToInt(scale * 10);
                return (byte)encoded;

            }
            if (index == 2 || index == 3) // normal strangth
            {
                var strength = index == 2 ? layer.normalStrength : layer.normalStrength2;

                // Encoding:
                // float value between 0 and 1 in 0.01 increementes maps to 0 - 100
                var encoded = Mathf.FloorToInt(strength * 100);
                return (byte)encoded;
            }
            if (index == 4) // noise strength
            {
                var strength = layer.noiseStrength;

                // Encoding:
                // float value between 0 and 1 in 0.01 increementes maps to 0 - 100
                var encoded = Mathf.FloorToInt(strength * 100);
                return (byte)encoded;
            }
            if (index == 5) // noise scale
            {
                var scale = layer.noiseScale;

                // Encoding:
                // float value between 0 and 100 in 1 increementes maps to 0 - 100
                var encoded = Mathf.FloorToInt(scale);
                return (byte)encoded;
            }
            return 0;
        }

        public static Texture2D TextureParameters(HexTerrainLayer[] layers)
        {
            if (layers == null || layers.Length == 0)
            {
                return null;
            }

            if (layers[0] == null)
            {
                return null;
            }

            // definining this here for now
            var maxLayerCount = 100;
            var parameterCount = 6;
            var parameterTexture = new Texture2D(parameterCount, maxLayerCount, TextureFormat.R8, false, true)
            {
                anisoLevel = 1,
                filterMode = FilterMode.Point
            };

            var data = parameterTexture.GetRawTextureData<byte>();

            for (var x = 0; x != parameterCount; ++x)
            {
                for (int i = 0, n = layers.Length; i < n; i++)
                {
                    var index = i * parameterCount + x;
                    data[index] = (byte)ParameterValue(layers[i], x);
                }
            }

            parameterTexture.Apply(false, false);
            return parameterTexture;
        }

        public bool TryGetHexTileTemplate(LargeHexTile largeHexTile, int elevation, int height, out HexTileTemplate hexTileTemplate)
        {
            var wetness = SampleWetnessMap(largeHexTile);

            if (_elevationBasedHexTileTemplates != null)
            {
                foreach (var item in _elevationBasedHexTileTemplates)
                {
                    if (elevation >= item.ElevationRange.x && elevation <= item.ElevationRange.y && (!wetness.HasValue || (item.Wetness & wetness.Value) != 0))
                    {
                        return TryGetWeightedRandomHexTileTemplate(item.HexTileTemplates, item.HexTileTemplatesTotalSpawnProbability, out hexTileTemplate);
                    }
                }
            }

            if (_heightBasedHexTileTemplates != null)
            {
                foreach (var item in _heightBasedHexTileTemplates)
                {
                    if (height >= item.HeightRange.x && height <= item.HeightRange.y && (!wetness.HasValue || (item.Wetness & wetness.Value) != 0))
                    {
                        return TryGetWeightedRandomHexTileTemplate(item.HexTileTemplates, item.HexTileTemplatesTotalSpawnProbability, out hexTileTemplate);
                    }
                }
            }

            hexTileTemplate = null;
            return false;
        }

        private static bool TryGetWeightedRandomHexTileTemplate(HexTileTemplateBySpawnProbability[] hexTileTemplates, int totalSpawnProbability, out HexTileTemplate hexTileTemplate)
        {
            if (totalSpawnProbability == 0)
            {
                hexTileTemplate = null;
                return false;
            }

            var randomValue = Random.Range(1, totalSpawnProbability + 1);

            foreach (var item in hexTileTemplates)
            {
                if (randomValue <= item.SpawnProbability)
                {
                    hexTileTemplate = item.HexTileTemplate;
                    return true;
                }

                randomValue -= item.SpawnProbability;
            }

            hexTileTemplate = null;
            return false;
        }

        private Wetness? SampleWetnessMap(LargeHexTile largeHexTile)
        {
            if (_wetnessMap == null)
            {
                return null;
            }

            var textureWidth = _wetnessMap.width;
            var textureHeight = _wetnessMap.height;
            var offsetCoordinates = largeHexTile.ToOffsetCoordinates();
            var sampleX = Mathf.RoundToInt(Mathf.Abs(offsetCoordinates.X) * _wetnessMapTiling.x) % textureWidth;
            var sampleY = Mathf.RoundToInt(Mathf.Abs(offsetCoordinates.Z) * _wetnessMapTiling.y) % textureHeight;
            var index = sampleY * textureWidth + sampleX;
            var color = _wetnessMapPixels[index];

            switch (color.grayscale)
            {
                case float d when d < 0.25f:
                    return Wetness.Wet;
                case float a when a >= 0.25f && a < 0.5f:
                    return Wetness.Moist;
                case float m when m >= 0.5f && m < 0.75f:
                    return Wetness.Arid;
                default:
                    return Wetness.Dry;
            }
        }
    }

}