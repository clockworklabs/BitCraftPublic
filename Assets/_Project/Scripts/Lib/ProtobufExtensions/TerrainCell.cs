using UnityEngine;
using System.Collections.Generic;


namespace BitCraft.Spacetime
{
    public partial class TerrainCell
    {
        public bool IsSubmerged => WaterLevel > Elevation;

        public HexCoordinates Coordinates
        {
            get => HexCoordinates.FromOffsetCoordinates(X, Z, Dimension);
            set
            {
                var coordinates = value.ToOffsetCoordinates();
                X = coordinates.X;
                Z = coordinates.Z;
            }
        }

        public Vector3 Position => GetPosition(Coordinates, Elevation);

        public Vector3 SurfacePosition => GetSurfacePosition(Coordinates, Elevation, WaterLevel);

        public int Biome => (int)(Biomes & 0xFF);

        public static float TerrainSpeedMultiplier(bool isSubmerged)
        {
            if (isSubmerged)
                return -1;

            return 1 / 5f; // Same speed on all terrain for now
        }

        public float TerrainSpeedMultiplier()
        {
            return TerrainSpeedMultiplier(IsSubmerged);
        }

        public HexCoordinates[] InnerCoordinate()
        {
            var coords = new HexCoordinates[7];
            var center = Coordinates.Scale(3);
            HexCoordinates coordinates;
            for (var i = 0; i != 7; ++i)
            {
                if (i == 6)
                {
                    coordinates = center;
                }
                else
                {
                    var direction = HexDirectionExtensions.Flat[i];
                    coordinates = center.Neighbor(direction);
                }

                coords[i] = coordinates;
            }

            return coords;
        }

        public static IEnumerable<HexCoordinates> CornerCoordinates(HexCoordinates cellCoordinates)
        {
            var center = cellCoordinates.Scale(3);
            HexCoordinates coordinates;
            for (var i = 0; i != 6; ++i)
            {
                var direction = HexDirectionExtensions.Pointy[i];
                coordinates = center.Neighbor(direction);
                yield return coordinates;
            }
        }

        public static Vector3 GetPosition(HexCoordinates coordinates, int elevation)
        {
            var position = coordinates.ToCenterPosition(true);
            position.y = elevation * HexMetrics.ElevationStep;
            return position;
        }

        public static Vector3 GetPosition(LargeHexTile coordinates, int elevation)
        {
            var position = coordinates.ToCenterPosition();
            position.y = elevation * HexMetrics.ElevationStep;
            return position;
        }

        public static Vector3 GetSurfacePosition(HexCoordinates coordinates, int elevation, int waterLevel)
        {
            var position = coordinates.ToCenterPosition(true);
            position.y = Mathf.Max(elevation, waterLevel) * HexMetrics.ElevationStep;
            return position;
        }
    }
}