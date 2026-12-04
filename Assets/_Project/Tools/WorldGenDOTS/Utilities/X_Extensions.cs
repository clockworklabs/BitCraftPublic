using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    /// <summary>
    /// Extension methods
    /// </summary>
    public static class X_Extensions
    {
        public static Color ToColor(this float4 f4)
        {
            return new Color(f4.x, f4.y, f4.z, f4.w);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool NextBoolChance(this Random random, float chance) => random.NextBoolChance((double)chance);

        public static bool NextBoolChance(this Random random, double chance)
        {
            return random.NextDouble() < chance;
        }
    }
}