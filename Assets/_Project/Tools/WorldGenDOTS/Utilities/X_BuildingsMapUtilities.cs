using System.Runtime.CompilerServices;
using Unity.Collections;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_BuildingsMapUtilities
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="index"></param>
        /// <param name="buildingIndex"></param>
        /// <param name="ignored"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsIgnored(int index, int buildingIndex, NativeArray<int> ignored)
        {
            if (index < 0 || index > ignored.Length)
            {
                return false;
            }

            return (ignored[index] & GetBitmask(buildingIndex)) > 0;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="buildingIndex"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetBitmask(int buildingIndex) => 1 << buildingIndex;

    }
}