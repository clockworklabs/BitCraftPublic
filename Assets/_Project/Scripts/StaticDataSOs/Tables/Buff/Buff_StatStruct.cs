using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BitCraft.Spacetime;

namespace BitCraft.StaticData
{
    public partial class Buff
    {
        [Serializable]
        public struct BuffStat
        {
            public CharacterStatType statType;
            public float value;
            public bool isPercent;

            public CsvStatEntry ToSats()
            {
                return new CsvStatEntry { Id = statType, Value = value, IsPct = isPercent };
            }
        }
    }
}