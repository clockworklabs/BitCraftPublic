
using System;

namespace BitCraft
{
    [Serializable]
    public struct GWM_Hex
    {
        public ulong Color;
        public byte LandType;
        public float ElevationNormalized;

        public GWM_Hex(ulong color, byte landType, float elevationNormalized)
        {
            Color = color;
            LandType = landType;
            ElevationNormalized = elevationNormalized;
        }
    }
}