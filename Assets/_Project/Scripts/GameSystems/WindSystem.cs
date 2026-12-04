using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;
using lisandroct.Core.Utils;
using BitCraft.Spacetime;

namespace BitCraft
{
    public static class WindSystem
    {
        public enum ContributionLevel
        {
            None = 0,
            Mid = 1,
            Max = 2
        }

        // Helper consts
        public const float MaxSpeedWindDegrees = 60.0f;
        public const float PartialSpeedWindDegrees = 120.0f;
        public static readonly float MaxSpeedWindDotProduct = Mathf.Cos(MaxSpeedWindDegrees * Mathf.Deg2Rad);
        public static readonly float PartialSpeedWindDotProduct = Mathf.Cos(PartialSpeedWindDegrees * Mathf.Deg2Rad);

        //Consts must match server and shader values
        private const long SEED = 1596423;
        private const double LOOP_RADIUS = 100_000;
        private const float NOISE_MUL = 10f; //Noise rarely reaches min/max values, so we multiply it to increase likelyhood of those values
        private const long TIMESTAMP_OFFSET = 1750000000000; //Make number smaller to minimize floating point errors

        // Debugging
        public static bool DebugMode = false;
        public static float DebugOutputRadians = 0;

        public static readonly Noise.OpenSimplex Noise = new Noise.OpenSimplex(SEED);

        private static WindParamsDesc[] _windParams;

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(FloatHexTile tile)
        {
            var pos = tile.ToCenterPositionVector2NoOriginOffset();
            return Sample(pos.x, pos.y, (ulong)ServerTime.CurrentTime);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(FloatHexTile tile, ulong time)
        {
            var pos = tile.ToCenterPositionVector2NoOriginOffset();
            return Sample(pos.x, pos.y, time);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(SmallHexTile tile)
        {
            var pos = tile.ToCenterPositionVector2NoOriginOffset();
            return Sample(pos.x, pos.y, (ulong)ServerTime.CurrentTime);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(SmallHexTile tile, ulong time)
        {
            var pos = tile.ToCenterPositionVector2NoOriginOffset();
            return Sample(pos.x, pos.y, time);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(LargeHexTile tile)
        {
            var pos = tile.ToCenterPosition2NoOriginOffset();
            return Sample(pos.x, pos.y, (ulong)ServerTime.CurrentTime);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(LargeHexTile tile, ulong time)
        {
            var pos = tile.ToCenterPosition2NoOriginOffset();
            return Sample(pos.x, pos.y, time);
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(Vector3 unityCoordinate)
        {
            if (DebugMode)
            {
                return Sample(0, 0, 0);
            }

            var xz = new Vector2(unityCoordinate.x, unityCoordinate.z);
            xz -= FloatingOriginManager.Offset.Data.xz();
            return Sample(xz.x, xz.y, (ulong)ServerTime.CurrentTime);
        }

        /// <returns>Returns normalized direction Vector3 (x, 0, z).</returns>
        public static Vector3 GetDirection(Vector3 unityCoordinate)
        {
            var radians = Sample(unityCoordinate);
            return new Vector3(Mathf.Cos(radians), 0, Mathf.Sin(radians));
        }

        /// <returns>Returns how much the wind is helping an object positioned at the forwardTransform,
        /// pointing down the forwardTransform's z-axis.</returns>
        public static ContributionLevel GetContributionLevel(Transform forwardTransform)
        {
            var wind = GetDirection(forwardTransform.position);
            var forward = forwardTransform.forward.sX0Z().normalized;
            var dot = Vector3.Dot(forward, wind);

            if (dot > MaxSpeedWindDotProduct)
            {
                return ContributionLevel.Max;
            }
            return dot > PartialSpeedWindDotProduct ? ContributionLevel.Mid : ContributionLevel.None;
        }

        /// <returns>Returns direction in radians [0..2PI]</returns>
        public static float Sample(double x, double y, ulong timeMs)
        {
            if (DebugMode)
            {
                return DebugOutputRadians;
            }

            //Sampled every frame by the wind-driven visuals, including while disconnected (logging out,
            //reconnecting), when there is no connection to read the wind parameters from. Same result as
            //having no parameters at all, which the div == 0 check below already handles.
            _windParams ??= SpacetimeService.conn?.Db.WindParamsDesc.Iter().ToArray();
            if (SpacetimeService.conn == null || _windParams == null)
            {
                return 0;
            }

            timeMs = timeMs - TIMESTAMP_OFFSET; //Make number smaller to minimize floating point errors
            double sum = 0;
            double div = 0;
            foreach (var wind in _windParams)
            {
                var (z, w) = GetWindPhase(wind, timeMs);
                sum += Noise.Evaluate(x * wind.Scale, y * wind.Scale, z, w) * wind.Weight;
                div += wind.Weight;
            }
            if (div == 0) return 0;
            var val = (float)(sum / div) + 1; //[0..2]
            val = (val * NOISE_MUL * Mathf.PI * 2) % (Mathf.PI * 2); //Noise rarely reaches min/max values, so we multiply it to increase likelyhood of those values
            return val;
        }

        public static (double, double) GetWindPhase(WindParamsDesc wind)
        {
            return GetWindPhase(wind, (ulong)ServerTime.CurrentTime);
        }

        public static (double, double) GetWindPhase(WindParamsDesc wind, ulong timeMs)
        {
            double timeMultiplier = SpacetimeService.conn.Db.WindDbgDesc.Id.Find(0)?.TimeMultiplier ?? 1;
            var phase = (double)timeMs / wind.CycleSec / 1000 * 2 * Math.PI * timeMultiplier;
            double z = Math.Sin(phase) * LOOP_RADIUS;
            double w = Math.Cos(phase) * LOOP_RADIUS;
            return (z, w);
        }
    }
}