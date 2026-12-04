using System.Collections.Generic;
using System.Linq;

namespace BitCraft.Spacetime
{
    public partial class MovementSpeed
    {
        public static float GetSpeedForSurfaceType(List<MovementSpeed> speed, byte surfaceType)
        {
            var st = (SurfaceType)surfaceType;
            foreach (var s in speed)
            {
                if (s.SurfaceType == st)
                {
                    return s.Speed;
                }
            }
            return 0f;
        }

        public static float GetSpeedForSurfaceType(List<MovementSpeed> speed, LargeHexTile coordinates, bool useWaterDepth)
        {
            if (!useWaterDepth)
            {
                return GetSpeedForSurfaceType(speed, (byte)TerrainChunks.GetSurfaceType(coordinates));
            }

            var chunk = TerrainChunks.GetTerrainChunk(coordinates);
            if (chunk == null)
            {
                return 1f;
            }
            var index = chunk.GetIndex(coordinates);
            var waterType = chunk.GetWaterBodyType(index);
            var depth = chunk.GetWaterDepthInt(index);

            return GetSpeedForSurfaceType(speed, waterType, depth);
        }

        public static float GetSpeedForSurfaceType(List<MovementSpeed> speed, SurfaceType surfaceType, int waterDepth)
        {
            if (waterDepth < Player.MIN_SWIM_DEPTH)
            {
                surfaceType = SurfaceType.Ground;
            }

            return GetSpeedForSurfaceType(speed, (byte)surfaceType);
        }
    }
}