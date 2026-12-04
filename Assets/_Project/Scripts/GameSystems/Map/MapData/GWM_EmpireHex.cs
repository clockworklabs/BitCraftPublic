using System;
using System.Collections.Generic;

namespace BitCraft
{
    [Serializable]
    public struct GWM_EmpireHex
    {
        public ulong EmpireId;
        public byte LandType;

        public GWM_EmpireHex(ulong empireId, byte landType)
        {
            EmpireId = empireId;
            LandType = landType;
        }
    }
}