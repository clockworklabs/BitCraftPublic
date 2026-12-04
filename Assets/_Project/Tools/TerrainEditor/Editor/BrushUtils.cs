using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;

namespace BitCraft.HexTerrainTools
{
    public static class BrushUtils
    {

        public static void CoordinatesInRadius(List<HexCoordinates> list, HexCoordinates center, int radius)
        {
            list.Clear();

            var coordinates = center;
            list.Add(coordinates);
            const HexDirection outDirection = HexDirection.Ne; // direction to move out for every ring
            for (var i = 1; i <= radius - 1; ++i)
            {
                coordinates = coordinates.Neighbor(outDirection);
                var direction = outDirection.NextFlat().NextFlat();
                for (var j = 0; j != 6; ++j)
                {
                    for (var k = 0; k != i; ++k)
                    {
                        coordinates = coordinates.Neighbor(direction);
                        list.Add(coordinates);
                    }

                    direction = direction.NextFlat();
                }
            }
        }

        public static void WeightedCoordinatesInRadius(List<(HexCoordinates, float)> list, HexCoordinates center, int radius, float smoothness = 0)
        {
            list.Clear();

            var coordinates = center;
            list.Add((coordinates, 1f));
            const HexDirection outDirection = HexDirection.Ne; // direction to move out for every ring
            var smoothnessRadius = radius * (1 - Mathf.Clamp01(smoothness));
            for (var i = 1; i <= radius - 1; ++i)
            {
                var w = i <= smoothnessRadius ? 1f : Mathf.SmoothStep(1, 0, (i - smoothnessRadius) / (radius - smoothnessRadius));
                coordinates = coordinates.Neighbor(outDirection);
                var direction = outDirection.NextFlat().NextFlat();
                for (var j = 0; j != 6; ++j)
                {
                    for (var k = 0; k != i; ++k)
                    {
                        coordinates = coordinates.Neighbor(direction);
                        list.Add((coordinates, w));
                    }

                    direction = direction.NextFlat();
                }
            }
        }
    }
}