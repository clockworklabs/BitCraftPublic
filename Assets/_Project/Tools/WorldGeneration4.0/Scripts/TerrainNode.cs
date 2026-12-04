using lisandroct.Core.Utils;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class TerrainNode : IHexNode
    {
        public enum NodeType
        {
            Sea,
            Lake,
            Land
        }

        public Vector2 WorldPosition => Coordinates.ToCenterPosition(true).sXZ();

        public NodeType Type { get; set; } = NodeType.Sea;

        public int DistanceToSea { get; set; }
        public float DistanceToSeaRelative { get; set; }

        public int DistanceToWater { get; set; }
        public float DistanceToWaterRelative { get; set; }

        public byte Biome { get; set; }

        public int[] DistancesToBiomes { get; set; }
        public float[] BiomesMultipliers { get; set; }

        public int DistanceToDifferentBiomes { get; set; }
        public float DistanceToDifferentBiomesRelative { get; set; }

        public short Elevation { get; set; }
        public short WaterLevel { get; set; }

        public bool Water => Type == NodeType.Sea || Type == NodeType.Lake;

        // public (BuildingDetails, HexCoordinates, HexDirection)[] Buildings { get; set; }
        // public (ResourceDetails, HexCoordinates)[] Resources { get; set; }
    }
}