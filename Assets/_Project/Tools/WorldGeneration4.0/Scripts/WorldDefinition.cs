using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Resources;
using BitCraft.WorldGeneration_4_0.Buildings;
using BitCraft.WorldGeneration_4_0.Peaks;
using BitCraft.WorldGeneration_4_0.Shapes;
using lisandroct.Core.Utils;
using UnityEngine;
using BitCraft.Spacetime;
using UnityEngine.Serialization;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldDefinition : ScriptableObject
    {
        // TODO: This is just ugly
        public const int TerrainChunkWidth = 32;
        public const int TerrainChunkHeight = 32;

        public const int Step = 5;

        [SerializeField]
        private Vector2Int _size = new Vector2Int(32, 32);
        public Vector2Int Size => _size;

        [SerializeField]
        private AnimationCurve _landCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public AnimationCurve LandCurve => _landCurve;

        [SerializeField]
        [Range(0, 1)]
        private float _noiseInfluence = 0.2f;
        public float NoiseInfluence => _noiseInfluence;

        [SerializeField]
        [Range(1, 128)]
        private short _seaLevel = 25;
        public short SeaLevel => _seaLevel;

        [SerializeField]
        [Range(1, 255)]
        private byte _regionIndex = 1;
        public byte RegionIndex { get => _regionIndex; set => _regionIndex = (byte)Mathf.Clamp(value, 1, 255); }

        [SerializeField]
        [Range(1, 255)]
        private byte _regionCount = 1;
        public byte RegionCount { get => _regionCount; set => _regionCount = (byte)Mathf.Clamp(value, 1, 255); }

        [Space]

        [SerializeField]
        [HideInInspector]
        private WorldMapDefinition _worldMap;
        public WorldMapDefinition WorldMap => _worldMap;

        [Space]

        [SerializeField]
        [HideInInspector]
        private BiomesMapDefinition _biomesMap;
        public BiomesMapDefinition BiomesMap => _biomesMap;

        [Space]

        [SerializeField]
        [HideInInspector]
        private MountainsMapDefinition _mountainsMap;
        public MountainsMapDefinition MountainsMap => _mountainsMap;

        [Space]

        [SerializeField]
        [HideInInspector]
        private BuildingsMapDefinition _buildingsMap;
        public BuildingsMapDefinition BuildingsMap => _buildingsMap;

        [Space]

        [FormerlySerializedAs("_entitiesMap")]
        [SerializeField]
        [HideInInspector]
        private ResourcesMapDefinition _resourcesMap;
        public ResourcesMapDefinition ResourcesMap => _resourcesMap;

        public static Vector2 GetWorldSize(Vector2Int size)
        {
            var coordinates = HexCoordinates.FromOffsetCoordinates(TerrainChunkWidth * size.x, TerrainChunkHeight * size.y, Dimensions.OVERWORLD);
            return coordinates.ToCenterPosition(true).sXZ();
        }
    }
}