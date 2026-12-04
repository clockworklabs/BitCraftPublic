using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.Audio
{
    public class SurroundingTileSamplerSettings : ScriptableObject
    {
        [Range(5, 40)]
        public int radius = 5;

        [Range(1, 20)]
        public float tickInterval = 3.0f;
    }
}