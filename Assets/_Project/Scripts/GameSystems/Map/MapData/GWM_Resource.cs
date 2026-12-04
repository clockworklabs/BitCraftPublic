using System;

namespace BitCraft
{
    [Serializable]
    public struct GWM_Resource
    {
        public short Biome;

        public GWM_Resource(short biome)
        {
            Biome = biome;
        }
    }
}