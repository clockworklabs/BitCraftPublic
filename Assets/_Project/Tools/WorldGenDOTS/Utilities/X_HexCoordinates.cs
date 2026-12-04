using System.Runtime.CompilerServices;
using BitCraft._Project.Tools.WorldGenDOTS.Data.Nodes;
using BitCraft.Spacetime;
using Unity.Collections;
using Unity.Mathematics;

namespace BitCraft._Project.Tools.WorldGenDOTS.Utilities
{
    public class X_HexCoordinates
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool GetNeighbor(int index, int neighborIndexLocal, NativeArray<X_TerrainNode> terrainNodes,
            int width, int depth, out int neighborIndex)
        {
            neighborIndex = GetNeighborValue(index, neighborIndexLocal, terrainNodes, width, depth);
            return neighborIndex >= 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool GetNeighbor_Immediate(int index, int neighborIndexLocal, NativeArray<X_TerrainNode> terrainNodes,
            int width, int depth, out int neighborIndex)
        {
            neighborIndex = GetNeighborValue_Immediate(index, neighborIndexLocal, terrainNodes, width, depth);
            return neighborIndex >= 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetNeighborValue(int index, int neighbourIndex, NativeArray<X_TerrainNode> terrainNodes,
            int width, int depth)
        {
            if (neighbourIndex < 0 || neighbourIndex >= 6)
            {
                return -1;
            }

            var node = terrainNodes[index];
            var coordinates = node.Coordinates;

            HexCoordinates neighborCoordinates;
            switch (neighbourIndex)
            {
                case 0:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Ne);
                    break;
                case 1:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Nw);
                    break;
                case 2:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.W);
                    break;
                case 3:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Sw);
                    break;
                case 4:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Se);
                    break;
                case 5:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.E);
                    break;
                default:
                    return -1;
            }

            var offset = neighborCoordinates.ToOffsetCoordinates();

            return GetIndex(offset.X, offset.Z, width, depth);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetNeighborValue_Immediate(int index, int neighbourIndex, NativeArray<X_TerrainNode> terrainNodes,
            int width, int depth)
        {
            if (neighbourIndex < 0 || neighbourIndex >= 6)
            {
                return -1;
            }

            var node = terrainNodes[index];
            var coordinates = node.Coordinates;

            HexCoordinates neighborCoordinates;
            switch (neighbourIndex)
            {
                case 0:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Ne);
                    break;
                case 1:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.E);
                    break;
                case 2:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Se);
                    break;
                case 3:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Sw);
                    break;
                case 4:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.W);
                    break;
                case 5:
                    neighborCoordinates = Neighbor(coordinates, HexDirection.Nw);
                    break;
                default:
                    return -1;
            }

            var offset = neighborCoordinates.ToOffsetCoordinates();

            return GetIndex(offset.X, offset.Z, width, depth);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetIndex(HexCoordinates coordinates, int width, int depth) =>
            GetIndex(coordinates.ToOffsetCoordinates(), width, depth);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetIndex(OffsetCoordinates coordinates, int width, int depth) =>
            GetIndex(coordinates.X, coordinates.Z, width, depth);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int GetIndex(int x, int z, int width, int depth)
        {
            if (x < 0 || x >= width || z < 0 || z >= depth)
            {
                return -1;
            }

            return z * width + x;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates Neighbor(HexCoordinates coords, HexDirection direction, int steps)
        {
            var offset = Offset(direction);
            return new HexCoordinates(coords.X + offset.x * steps, coords.Z + offset.y * steps, coords.Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static HexCoordinates Neighbor(HexCoordinates coords, HexDirection direction)
        {
            var offset = Offset(direction);
            return new HexCoordinates(coords.X + offset.x, coords.Z + offset.y, coords.Dimension);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int2 Offset(HexDirection direction)
        {
            var xoffset = 0;
            var zoffset = 0;
            switch (direction)
            {
                case HexDirection.Ne:
                    xoffset = 0;
                    zoffset = 1;
                    break;
                case HexDirection.Ene:
                    xoffset = 1;
                    zoffset = 1;
                    break;
                case HexDirection.E:
                    xoffset = 1;
                    zoffset = 0;
                    break;
                case HexDirection.Ese:
                    xoffset = 2;
                    zoffset = -1;
                    break;
                case HexDirection.Se:
                    xoffset = 1;
                    zoffset = -1;
                    break;
                case HexDirection.S:
                    xoffset = 1;
                    zoffset = -2;
                    break;
                case HexDirection.Sw:
                    xoffset = 0;
                    zoffset = -1;
                    break;
                case HexDirection.Wsw:
                    xoffset = -1;
                    zoffset = -1;
                    break;
                case HexDirection.W:
                    xoffset = -1;
                    zoffset = 0;
                    break;
                case HexDirection.Wnw:
                    xoffset = -2;
                    zoffset = 1;
                    break;
                case HexDirection.Nw:
                    xoffset = -1;
                    zoffset = 1;
                    break;
                case HexDirection.N:
                    xoffset = -1;
                    zoffset = 2;
                    break;
            }

            return new int2(xoffset, zoffset);
        }


        /// <summary>
        /// 
        /// </summary>
        /// <param name="center"></param>
        /// <param name="radius"></param>
        /// <returns></returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static NativeList<HexCoordinates> Ring(HexCoordinates center, int radius)
        {
            var ringList = new NativeList<HexCoordinates>(Allocator.Temp);
            if (radius <= 0)
            {
                ringList.Add(center);
                return ringList;
            }

            var direction = HexDirection.Ne;
            var coordinates = center.Neighbor(direction.NextFlat().NextFlat(), radius);
            for (int j = 0; j < 6; j++)
            {
                for (int k = 0; k < radius; k++)
                {
                    coordinates = coordinates.Neighbor(direction);
                    ringList.Add(coordinates);
                }
                direction = direction.PreviousFlat();
            }

            return ringList;
        }

    }
}