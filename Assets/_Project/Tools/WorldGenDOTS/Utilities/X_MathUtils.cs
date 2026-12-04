using System.Runtime.CompilerServices;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_MathUtils
    {
        /// <summary>
        /// Converts a 2D position to a 1D index.
        /// </summary>
        /// <param name="textureXY"></param>
        /// <param name="width"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ConvertTo1D(Vector2 textureXY, int width)
        {
            return (int)(width * textureXY.y + textureXY.x);
        }

        /// <summary>
        /// Converts a 2D position to a 1D index.
        /// </summary>
        /// <param name="x"></param>
        /// <param name="y"></param>
        /// <param name="width"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ConvertTo1D(int x, int y, int width)
        {
            return width * y + x;
        }

        /// <summary>
        /// Converts a 1D position in an array to a 2D position.
        /// Note: backwards from row, column
        /// </summary>
        /// <param name="mapPos1D"></param>
        /// <param name="width"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 ConvertTo2D(int mapPos1D, int width)
        {
            return new int2(mapPos1D % width, mapPos1D / width);
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="peakPosition"></param>
        /// <param name="p"></param>
        /// <param name="center"></param>
        /// <param name="radius"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector2 PointOnCircumference(Vector2 peakPosition, Vector2 p, Vector2 center, float radius)
        {
            var dp = p - peakPosition;

            var a = dp.sqrMagnitude;
            if (math.abs(a) < float.Epsilon)
            {
                return Vector2.negativeInfinity;
            }

            var b = 2 * (dp.x * (peakPosition.x - center.x) + dp.y * (peakPosition.y - center.y));
            var c = center.x * center.x + center.y * center.y;
            c += peakPosition.sqrMagnitude;
            c -= 2 * Vector2.Dot(center, peakPosition);
            c -= radius * radius;
            var bb4ac = b * b - 4 * a * c;
            if (bb4ac < 0)
            {
                return Vector2.negativeInfinity;
            }

            var mu1 = (-b + math.sqrt(bb4ac)) / (2 * a);
            var mu2 = (-b - math.sqrt(bb4ac)) / (2 * a);

            var int0 = new Vector2(peakPosition.x + mu1 * (p.x - peakPosition.x),
                peakPosition.y + mu1 * (p.y - peakPosition.y));
            var int1 = new Vector2(peakPosition.x + mu2 * (p.x - peakPosition.x),
                peakPosition.y + mu2 * (p.y - peakPosition.y));

            var d0 = int0 - p;
            var d1 = int0 - peakPosition;
            return d0.sqrMagnitude < d1.sqrMagnitude ? int0 : int1;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Random CreateRandom(int value)
        {
            return CreateRandom((uint)value);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Random CreateRandom(uint value)
        {
            return value > 0 ? new Random(value) : new Random(1);
        }
    }
}