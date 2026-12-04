using UnityEngine;
using System.Collections.Generic;
using BitCraft.Spacetime;
using BitCraft;

namespace HexGridUtil
{
    public static class CircleCast
    {
        public static IEnumerable<SmallHexTile> CalculateCircleCollisions(Vector3 center, uint dimension, float radius)
        {
            yield return SmallHexTile.FromPosition(center, dimension);

            // If radius is bigger than inner + outer radius this method will give incorrect results!
            if (radius > (HexMetrics.InnerRadius + HexMetrics.OuterRadius))
            {
                Debug.LogError($"Unexpected radius of length {radius:0.#} which is greater than Hex inner + outer  radius ({HexMetrics.InnerRadius:0.#} + {HexMetrics.OuterRadius:0.#}). Returning empty collision list");
                yield break;
            }

            // Sample points on the circumference of the circle in 30 deg intervals
            var step = Mathf.PI / 6; // 30 degrees in radians
            for (var i = 0; i != 12; ++i)
            {
                // Add a small offset to the angle to avoid falling on hexagon boundaries (which I don't think matters, but why risk it?)
                var angle = i * step + 0.1f;
                var x = center.x + radius * Mathf.Cos(angle);
                var z = center.z + radius * Mathf.Sin(angle);
                yield return SmallHexTile.FromPosition(new Vector3(x, 0, z), dimension);
            }
        }

        public static IEnumerable<LargeHexTile> CalculateCircleCollisionsLarge(Vector3 center, uint dimension, float radius)
        {
            yield return LargeHexTile.FromPosition(center, dimension);

            // If radius is bigger than inner + outer radius this method will give incorrect results!
            if (radius > (HexMetrics.InnerRadius + HexMetrics.OuterRadius))
            {
                Debug.LogError($"Unexpected radius of length {radius:0.#} which is greater than Hex inner + outer  radius ({HexMetrics.InnerRadius:0.#} + {HexMetrics.OuterRadius:0.#}). Returning empty collision list");
                yield break;
            }

            // Sample points on the circumference of the circle in 30 deg intervals
            var step = Mathf.PI / 6; // 30 degrees in radians
            for (var i = 0; i != 12; ++i)
            {
                // Add a small offset to the angle to avoid falling on hexagon boundaries (which I don't think matters, but why risk it?)
                var angle = i * step + 0.1f;
                var x = center.x + radius * Mathf.Cos(angle);
                var z = center.z + radius * Mathf.Sin(angle);
                yield return LargeHexTile.FromPosition(new Vector3(x, 0, z), dimension);
            }
        }

        public static HashSet<SmallHexTile> CalculateCastCollisions(Vector3 start, Vector3 end, uint dimension, float radius)
        {
            if (radius < 0.001f)
            {
                //Prevent infinite loop
                Debug.LogError("Radius too small");
                return null;
            }

            var r = new HashSet<SmallHexTile>();
            BitCraft.HexTerrain.CircleCastOnGrid(new Vector2(start.x, start.z), new Vector2(end.x, end.z), dimension, radius, (a, b) =>
            {
                if (!r.Contains(a))
                    r.Add(a);
                if (!r.Contains(b))
                    r.Add(b);
                return true;
            });
            return r;


            //TODO
            //Currently this algorithm samples a number of points on circle as it moves circle from start to end
            //This means that many tiles will be processed multiple times and we need to keep track of which ones were already processed
            //This also means that the smaller the radius the more samples we'll need to process
            //An alternative approach might be to treat hexes as circles and do line-circle or circle-circle intersections
            //This means more math, but should be more performant on larger paths

            var samplingSteps = (int)((start - end).magnitude / radius);
            var coordinates = new HashSet<SmallHexTile>();
            var center = start;
            var step = (end - start).normalized * radius;

            // Sample on the (end - start) vector, at intervals of length 'radius'.
            // At each sample location get the collisions for a circle centered there.
            for (var i = 0; i != samplingSteps + 1; ++i)
            {
                var collisions = CalculateCircleCollisions(center, dimension, radius);
                foreach (var cell in collisions)
                {
                    if (!coordinates.Contains(cell))
                    {
                        coordinates.Add(cell);
                    }
                }
                center = center + step;
            }

            // Get the collisions at the end location as well
            foreach (var cell in CalculateCircleCollisions(end, dimension, radius))
            {
                if (!coordinates.Contains(cell))
                {
                    coordinates.Add(cell);
                }
            }

            return coordinates;
        }

    }

}