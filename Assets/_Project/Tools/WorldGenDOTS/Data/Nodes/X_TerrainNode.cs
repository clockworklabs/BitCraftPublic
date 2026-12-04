using BitCraft._Project.Tools.WorldGenDOTS.Enumerations;
using BitCraft.WorldGeneration_4_0;
using lisandroct.Core.Utils;
using UnityEngine;

namespace BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes
{
    /// <summary>
    /// DOTS translation for <see cref="TerrainNode"/>
    /// </summary>
    public struct X_TerrainNode
    {
        public HexCoordinates Coordinates;

        public Vector2 WorldPosition => Coordinates.ToCenterPosition(true).sXZ();

        public X_NodeType Type;

        public int DistanceToSea { get; set; }
        public float DistanceToSeaRelative { get; set; }

        public int DistanceToWater { get; set; }
        public float DistanceToWaterRelative { get; set; }

        public uint Biomes { get; set; }

        public int DistanceToDifferentBiomes { get; set; }
        public float DistanceToDifferentBiomesRelative { get; set; }

        public short Elevation { get; set; }
        public short WaterLevel { get; set; }
        public uint BiomeDensity { get; set; }
        public short LakeDepth { get; set; }
        public bool Water => Type == X_NodeType.Sea ||
                             Type == X_NodeType.Lake ||
                             Type == X_NodeType.River;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="nodeParameterCode"></param>
        /// <returns></returns>
        public int GetPropertyFromParameterCode(X_NodeParameterCode nodeParameterCode)
        {
            switch (nodeParameterCode)
            {
                case X_NodeParameterCode.Elevation: return Elevation;
                case X_NodeParameterCode.WaterLevel: return WaterLevel;
            }

            return -1;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="nodeParameterCode"></param>
        /// <param name="val"></param>
        public void SetPropertyFromParameterCode(X_NodeParameterCode nodeParameterCode, int val)
        {
            switch (nodeParameterCode)
            {
                case X_NodeParameterCode.Elevation: Elevation = (short)val; break;
                case X_NodeParameterCode.WaterLevel: WaterLevel = (short)val; break;
            }
        }
    }
}