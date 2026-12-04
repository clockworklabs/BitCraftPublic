using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities.UniversalDelegates;
using UnityEngine;

namespace BitCraft.Spacetime
{
    public partial class CsvStatEntry
    {
        public float ApplyToValue(float val)
        {
            return IsPct ? (val * (1 + Value)) : (val + Value);
        }
    }
}