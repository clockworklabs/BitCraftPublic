//#define INFINITE_LOOP_SAFEGUARD

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    public static partial class HexMeshGenerator
    {
        #region Floor
        public static Mesh GenerateFloorMesh(List<SmallHexTile> footprint, int elevation, bool addFloatingOriginOffset = true)
        {
            List<Vector3> verts = new List<Vector3>(footprint.Count);
            List<Vector2> uvs = new List<Vector2>(verts.Capacity);
            List<int> ind = new List<int>(verts.Count * 2);

            foreach (var fp in footprint)
            {
                //TODO large footprints COULD have more than 65k indices (Unity Mesh.SetIndices limit)
                //Optimize: some (most) verts will appear multiple times

                var nodePos = fp.ToCenterPosition(addFloatingOriginOffset);
                int lastVert = verts.Count;
                for (int i = 0; i < 6; i++)
                {
                    var vertMul = HexMetrics.VertPointyDirectionMultipliers2D[i];
                    verts.Add(nodePos + new Vector3(vertMul.x * HexMetrics.InnerRadius, elevation, vertMul.y * HexMetrics.OuterRadius));
                    uvs.Add(new Vector2((vertMul.y + 1) / 2, (vertMul.x + 1) / 2)); //x and z need to be swapped because the texture we're using is pointy in the wrong direction
                }

                ind.Add(lastVert + 0);
                ind.Add(lastVert + 4);
                ind.Add(lastVert + 5);
                ind.Add(lastVert + 0);
                ind.Add(lastVert + 3);
                ind.Add(lastVert + 4);
                ind.Add(lastVert + 0);
                ind.Add(lastVert + 1);
                ind.Add(lastVert + 3);
                ind.Add(lastVert + 1);
                ind.Add(lastVert + 2);
                ind.Add(lastVert + 3);
            }

            if (verts.Count >= ushort.MaxValue || ind.Count > ushort.MaxValue)
            {
                Debug.LogError("Interior floor has too many verts or indices - mesh might look incorrect or have artifacts");
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            return m;
        }
        #endregion

        #region Walls
        public struct WallGenerationSettings
        {
            public float WallHeight;
            public float DistanceFromTileCenterMultiplierOutside; //Multiplier for when you want a wall to be inside / outside the tile instead of on the edge
            public float DistanceFromTileCenterMultiplierHole; //Similar to the above, but usually inverse
            public float UvScaleX;
            public bool ReverseTriangles;
            public bool InvertHoleWalls; //If this is true and OuterBorder vert order is CW HoleBorders vert order will be CCW
            public bool DontGenerateInteriorWalls;
            public bool GenerateNormals;
            public bool ExcludeFloatingOriginOffset;

            public static WallGenerationSettings Default()
            {
                const float DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE = 0.95f;
                const float DISTANCE_FROM_CENTER_MULTIPLIER_HOLE = 2 - DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE;
                return new WallGenerationSettings()
                {
                    WallHeight = 3f,
                    DistanceFromTileCenterMultiplierOutside = DISTANCE_FROM_CENTER_MULTIPLIER_OUTSIDE,
                    DistanceFromTileCenterMultiplierHole = DISTANCE_FROM_CENTER_MULTIPLIER_HOLE,
                    UvScaleX = 0.1f,
                    ReverseTriangles = false,
                    InvertHoleWalls = false,
                    DontGenerateInteriorWalls = true,
                    GenerateNormals = false,
                };
            }

            public override string ToString()
            {
                return $"WallGenerationSettings (DontGenerateInteriorWalls: {DontGenerateInteriorWalls}, GenerateNormals: {GenerateNormals})";
            }
        }

        struct FootprintBorderInfo
        {
            // Breaks up a footprint into meaningful regions that we can calculate borders for
            // Each border is a list of tiles in CW direction with borders being on the outer edges of tiles
            // Ex. In the following case there will be 2 entries in OutsideBorders and 1 in HoleBorders (hole in the big area)
            //      +         +
            //    /   \      / \
            //  /       \   |   |
            // |    +    |   \ /
            // |   | |   |    +
            // |    +    |
            // |         |
            //  \       /
            //    \   /
            //      +

            public List<List<SmallHexTile>> OutsideBorders;
            public List<List<SmallHexTile>> HoleBorders;
        }

        private static List<HashSet<SmallHexTile>> ProcessingFootprintShapes = new List<HashSet<SmallHexTile>>(4);
        private static Queue<SmallHexTile> ProcessingOpenQueue = new Queue<SmallHexTile>(250);
        private static HashSet<SmallHexTile> ProcessingOpenQueueHash = new HashSet<SmallHexTile>(250);
        private static HashSet<SmallHexTile> ProcessedTiles = new HashSet<SmallHexTile>(250);
        private static HashSet<SmallHexTile> ProcessingFootprintShapeQueue = new HashSet<SmallHexTile>(60);//Keep this a HashSet so that hole flood fill can remove elements from it
        private static HashSet<SmallHexTile> ProcessingHoleFootprint = new HashSet<SmallHexTile>(60);
        private static Queue<SmallHexTile> ProcessingHoleQueue = new Queue<SmallHexTile>(60);
        private static HashSet<SmallHexTile> ProcessingHoleQueueHash = new HashSet<SmallHexTile>(60);

#if INFINITE_LOOP_SAFEGUARD
        private const int MAX_ITERATIONS = 10000; //Safe-guard against infinite loops
#endif

        public static Mesh GenerateWallMesh(IEnumerable<SmallHexTile> footprint, WallGenerationSettings settings)
        {
            var footprintList = new HashSet<SmallHexTile>(footprint);
            lock (ProcessingFootprintShapes) //This shouldn't be needed, but it's here for safety
            {
#if INFINITE_LOOP_SAFEGUARD
                if (System.Threading.Thread.CurrentThread != GameInitializer.MainThread)
                {
                    var t = System.Threading.Thread.CurrentThread;
                    Debug.LogError($"GenerateWallMesh is called from non-main thread ([{t.ManagedThreadId}] - {t.Name}). This WILL fail");
                }

                if (ProcessingFootprintShapes.Count != 0 | ProcessingOpenQueue.Count != 0 | ProcessedTiles.Count != 0 |
                    ProcessingFootprintShapeQueue.Count != 0 | ProcessingHoleFootprint.Count != 0 | ProcessingHoleQueue.Count != 0)
                {
                    Debug.LogError($"GenerateWallMesh is starting with non-reset state. Infinite loop is likely to happen.\r\n" +
                        $"{ProcessingFootprintShapes.Count} {ProcessingOpenQueue.Count} {ProcessedTiles.Count} " +
                        $"{ProcessingFootprintShapeQueue.Count} {ProcessingHoleFootprint.Count} {ProcessingHoleQueue.Count}\r\n" +
                        $"{Log.WorldInfo}, settings: {settings}, input footprint: {footprintList.Aggregate("", (a, b) => a + ", " + b)}");
                }
#endif

                try
                {
                    var borders = WallsProcessFootprint(footprintList);
                    if (settings.GenerateNormals)
                    {
                        return WallsGenerateBorderMeshWithNormals(borders, settings);
                    }
                    else
                    {
                        return WallsGenerateBorderMesh(borders, settings);
                    }
                }
                catch (Exception e)
                {
                    Log.Error("Error while generating wall mesh. See subsequent logs for more details");
                    Log.Exception(e);
                    Log.Error($"{Log.WorldInfo}, settings: {settings}, input footprint: {footprintList.Aggregate("", (a, b) => a + ", " + b)}");
                    throw;
                }
#if INFINITE_LOOP_SAFEGUARD
                finally
                {
                    if (ProcessingFootprintShapes.Count != 0 | ProcessingOpenQueue.Count != 0 | ProcessedTiles.Count != 0 |
                        ProcessingFootprintShapeQueue.Count != 0 | ProcessingHoleFootprint.Count != 0 | ProcessingHoleQueue.Count != 0)
                    {
                        Debug.LogError($"GenerateWallMesh didn't reset its state by the end of execution. Something likely went wrong.\r\n" +
                            $"{ProcessingFootprintShapes.Count} {ProcessingOpenQueue.Count} {ProcessedTiles.Count} " +
                            $"{ProcessingFootprintShapeQueue.Count} {ProcessingHoleFootprint.Count} {ProcessingHoleQueue.Count}\r\n" +
                            $"{Log.WorldInfo}, settings: {settings}, input footprint: {footprintList.Aggregate("", (a, b) => a + ", " + b)}");

                        ProcessingFootprintShapes.Clear();
                        ProcessingOpenQueue.Clear();
                        ProcessedTiles.Clear();
                        ProcessingFootprintShapeQueue.Clear();
                        ProcessingHoleFootprint.Clear();
                        ProcessingHoleQueue.Clear();
                    }
                }
#endif
            }
        }

        private static FootprintBorderInfo WallsProcessFootprint(HashSet<SmallHexTile> footprint)
        {
            //This gets a bit complicated, but here's a gist of what this method does
            //A footprint can consist of multiple individual shapes that do not overlap, so in order to generate correct borders we first need to detect those
            //We do this by picking any footprint tile and flood-filling its neighbors. Everything that doesn't get flood-filled is part of another shape(s)
            //We then need to figure out if shapes have holes inside of them. This is a bit more complicated. We do this one shape at a time
            //First we calculate border of a shape. We need to do that regardless, but they are also used in the algo
            //Then we pick a tile that is inside the shape and not part of the border by looping through shape footprint until we find one
            //We then flood-fill the shape ignoring borders. If we find a tile that's not part of the footprint then we found a hole
            //We flood-fill the hole and add it to the list. We then calculate its borders and add it to the result

#if INFINITE_LOOP_SAFEGUARD
            footprint = footprint.Clone();
            int loopCount; //Safe-guard against infinite loops
#endif

            #region Detect individual shapes
#if INFINITE_LOOP_SAFEGUARD
            loopCount = MAX_ITERATIONS;
#endif
            while (footprint.Count > 0)
            {
                HashSet<SmallHexTile> curShape = new HashSet<SmallHexTile>(footprint.Count);
                var first = footprint.First();
                ProcessingOpenQueue.Enqueue(first);
                ProcessingOpenQueueHash.Add(first);

                //Flood-fill footprint
                while (ProcessingOpenQueue.Count > 0)
                {
#if INFINITE_LOOP_SAFEGUARD
                    if (loopCount-- == 0)
                    {
                        throw new Exception($"Infinite loop while flood-filling footprint.\r\n" +
                            $"Remaining footprint tiles: {footprint.Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                            $"curShape (20/{curShape.Count}): {curShape.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                            $"Open queue (20/{ProcessingOpenQueue.Count}): {ProcessingOpenQueue.Take(20).Aggregate("", (a, b) => a + ", " + b)}");
                    }
#endif
                    var cur = ProcessingOpenQueue.Dequeue();
                    ProcessingOpenQueueHash.Remove(cur);
                    var oldCount = footprint.Count;
                    footprint.Remove(cur);
                    if (oldCount != footprint.Count)
                    {
                        curShape.Add(cur);
                        foreach (var neighbor in cur.ImmediateNeighbors)
                        {
                            if (!curShape.Contains(neighbor) && !ProcessingOpenQueueHash.Contains(neighbor))
                            {
                                ProcessingOpenQueue.Enqueue(neighbor);
                                ProcessingOpenQueueHash.Add(neighbor);
                            }
                        }
                    }
                }

                ProcessingFootprintShapes.Add(curShape);
            }
            #endregion

            FootprintBorderInfo r = new FootprintBorderInfo();
            r.OutsideBorders = new List<List<SmallHexTile>>(ProcessingFootprintShapes.Count);

            #region Detect holes
            foreach (var curShape in ProcessingFootprintShapes)
            {
                var (border, borderHash) = WallsFindFootprintBorder(curShape);
                r.OutsideBorders.Add(border);

                //Find an inside tile to start flood fill
                SmallHexTile startNeighbor = default;
                foreach (var footprintTile in curShape)
                {
                    if (!borderHash.Contains(footprintTile))
                    {
                        startNeighbor = footprintTile;
                        break;
                    }
                }
                if (startNeighbor == default)//Small footprint; no tiles that aren't part of the border
                {
                    continue;
                }

                //Flood fill the shape and look for tiles that aren't a part of the footprint
                ProcessingFootprintShapeQueue.Add(startNeighbor);
#if INFINITE_LOOP_SAFEGUARD
                loopCount = MAX_ITERATIONS;
#endif
                while (ProcessingFootprintShapeQueue.Count > 0)
                {
#if INFINITE_LOOP_SAFEGUARD
                    if (loopCount-- == 0)
                    {
                        throw new Exception("Infinite loop while flood-filling shape.\r\n" +
                            $"startNeighbor: {startNeighbor}\r\n" +
                            $"curShape: {curShape.Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                            $"ProcessingFootprintShapeQueue (20/{ProcessingFootprintShapeQueue.Count}): {ProcessingFootprintShapeQueue.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                            $"ProcessedTiles (20/{ProcessedTiles.Count}): {ProcessedTiles.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                            $"ProcessedTiles (dedup)): {ProcessedTiles.Distinct().Aggregate("", (a, b) => a + ", " + b)}");
                    }
#endif
                    var cur = ProcessingFootprintShapeQueue.First();
                    ProcessingFootprintShapeQueue.Remove(cur);
                    ProcessedTiles.Add(cur);
                    if (curShape.Contains(cur))
                    {
                        foreach (var neighbor in cur.ImmediateNeighbors)
                        {
                            if (!ProcessedTiles.Contains(neighbor) && !ProcessingFootprintShapeQueue.Contains(neighbor))
                            {
                                if (borderHash.Contains(cur) && !curShape.Contains(neighbor)) //We're outside filled shape
                                {
                                    continue;
                                }
                                ProcessingFootprintShapeQueue.Add(neighbor);
                            }
                        }
                    }
                    else
                    {
                        //Found a hole. Flood fill it
                        ProcessingHoleQueue.Enqueue(cur);
                        ProcessingHoleQueueHash.Add(cur);
#if INFINITE_LOOP_SAFEGUARD
                        int loopCount2 = MAX_ITERATIONS;
#endif
                        while (ProcessingHoleQueue.Count > 0)
                        {
#if INFINITE_LOOP_SAFEGUARD
                            if (loopCount2-- == 0)
                            {
                                throw new Exception("Infinite loop while flood-filling a hole.\r\n" +
                                    $"startNeighbor: {startNeighbor}\r\n" +
                                    $"curShape: {curShape.Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                                    $"ProcessingFootprintShapeQueue (20/{ProcessingFootprintShapeQueue.Count}): {ProcessingFootprintShapeQueue.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                                    $"ProcessingHoleFootprint (20/{ProcessingHoleFootprint.Count}): {ProcessingHoleFootprint.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                                    $"ProcessingHoleFootprint (dedup)): {ProcessingHoleFootprint.Distinct().Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                                    $"ProcessedTiles (20/{ProcessedTiles.Count}): {ProcessedTiles.Take(20).Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                                    $"ProcessedTiles (dedup)): {ProcessedTiles.Distinct().Aggregate("", (a, b) => a + ", " + b)}");
                            }
#endif
                            var curHole = ProcessingHoleQueue.Dequeue();
                            ProcessingHoleQueueHash.Remove(curHole);
                            ProcessingHoleFootprint.Add(curHole);
                            ProcessingFootprintShapeQueue.Remove(curHole);
                            ProcessedTiles.Add(curHole);
                            foreach (var neighbor in curHole.ImmediateNeighbors)
                            {
                                if (!ProcessedTiles.Contains(neighbor) && !ProcessingHoleQueueHash.Contains(neighbor) && !curShape.Contains(neighbor))
                                {
                                    ProcessingHoleQueue.Enqueue(neighbor);
                                    ProcessingHoleQueueHash.Add(neighbor);
                                }
                            }
                        }

                        var (holeBorder, _) = WallsFindFootprintBorder(ProcessingHoleFootprint);
                        if (r.HoleBorders == null)
                        {
                            r.HoleBorders = new List<List<SmallHexTile>>();
                        }
                        r.HoleBorders.Add(holeBorder);
                        ProcessingHoleFootprint.Clear();
                    }
                }

                ProcessedTiles.Clear();
            }
            #endregion

            ProcessingFootprintShapes.Clear();

            return r;
        }

        private static (List<SmallHexTile>, HashSet<SmallHexTile>) WallsFindFootprintBorder(HashSet<SmallHexTile> footprint)
        {
            if (footprint.Count == 0)
            {
                return (new List<SmallHexTile>(0), new HashSet<SmallHexTile>(0));
            }
            if (footprint.Count == 1)
            {
                return (new List<SmallHexTile>(footprint), new HashSet<SmallHexTile>(footprint));
            }

            var directions = HexDirectionExtensions.Flat;
            int curDirectionIndex = 1;//Start with E

            SmallHexTile curTile = footprint.First();
            int minx = curTile.Coordinates.X;
            int miny = curTile.Coordinates.Y;
            foreach (var fp in footprint.Skip(1))
            {
                if (fp.Coordinates.X < minx || (fp.Coordinates.X == minx && fp.Coordinates.Y < miny))
                {
                    minx = fp.Coordinates.X;
                    miny = fp.Coordinates.Y;
                    curTile = fp;
                }
            }
            var startTile = curTile;
            List<SmallHexTile> result = new List<SmallHexTile>(footprint.Count);
            HashSet<SmallHexTile> resultHash = new HashSet<SmallHexTile>(footprint.Count);
            //"Walk" the perimiter until we return to startTile
#if INFINITE_LOOP_SAFEGUARD
            int loopCount = MAX_ITERATIONS;
#endif
            while (true)
            {
#if INFINITE_LOOP_SAFEGUARD
                if (loopCount-- == 0)
                {
                    throw new Exception("Infinite loop while detecting footprint perimiter.\r\n" +
                        $"startTile: {startTile}\r\n" +
                        $"directions: {directions.Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                        $"Footprint: {footprint.Aggregate("", (a, b) => a + ", " + b)}\r\n" +
                        $"result (50/{result.Count}): {result.Take(50).Aggregate("", (a, b) => a + ", " + b)}");
                }
#endif
                for (int i = 0; i < 6; i++)
                {
                    var curDirection = directions[(curDirectionIndex + i) % 6];
                    var neighbor = curTile.Neighbor(curDirection);
                    if (footprint.Contains(neighbor))
                    {
                        if (curTile == startTile && resultHash.Contains(neighbor))
                        {
                            return (result, resultHash);
                        }
                        result.Add(neighbor);
                        resultHash.Add(neighbor);
                        curDirectionIndex = (curDirectionIndex + i + 5) % 6;//+5 to account for non-convex shapes
                        curTile = neighbor;
                        break;
                    }
                }
            }
        }

        private static Mesh WallsGenerateBorderMesh(FootprintBorderInfo borders, WallGenerationSettings settings)
        {
            List<Vector3> verts = new List<Vector3>(((borders.OutsideBorders?.Sum((a) => a.Count) + borders.HoleBorders?.Sum((a) => a.Count)) ?? 0) * 2 * 4);//4 sides per tile
            List<Vector2> uvs = new List<Vector2>(verts.Capacity);
            List<int> ind = new List<int>(verts.Count * 3 / 2);

            void ProcessBorder(List<SmallHexTile> border, float distanceFromCenterMultiplier, bool reverseTriangles)
            {
                float tileW = HexMetrics.InnerRadius * distanceFromCenterMultiplier;
                float tileH = HexMetrics.OuterRadius * distanceFromCenterMultiplier;
                float lastElevation = float.MinValue;

                for (int i = 0; i < border.Count; i++)
                {
                    var prev = border[(i - 1 + border.Count) % border.Count];//Add border.Count to avoid -1 for first element
                    var cur = border[i];
                    var next = border[(i + 1) % border.Count];
                    var nodePos = cur.Coordinates.ToCenterPosition(addFloatingOriginOffset: !settings.ExcludeFloatingOriginOffset);

                    //Figure out directions of previous and next tiles
                    HexDirection prevDirection;
                    HexDirection nextDirection;
                    if (border.Count == 1) //Only 1 cell needs to be enclosed
                    {
                        prevDirection = HexDirection.E;
                        nextDirection = HexDirection.E + 12 + 1;
                    }
                    else
                    {
                        prevDirection = cur.DirectionOfNeighbor(prev).Value;
                        nextDirection = cur.DirectionOfNeighbor(next).Value;
                        if (nextDirection <= prevDirection)
                        {
                            nextDirection += 12;
                        }
                    }

                    void AddVert(HexDirection edgeDirection, float tileElevation)
                    {
                        var vertMul = HexMetrics.VertDirectionMultipliers[((int)edgeDirection + 1) % 12];
                        int lastInd = verts.Count;
                        verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation, vertMul.z * tileH));
                        verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation + settings.WallHeight, vertMul.z * tileH));
                        float uvx = lastInd / 2 * settings.UvScaleX;
                        uvs.Add(new Vector2(uvx, 0));
                        uvs.Add(new Vector2(uvx, 1));
                    }

                    var tileElevation = lastElevation;
                    // DAB Note: how do we render borders that fall outside loaded chunks?
                    // Get a default elevation if the tile is outside loaded chunks
                    var tileElevationRaw = TerrainChunkState.GetSurfaceElevation(cur) * HexMetrics.ElevationStep;
                    if (tileElevationRaw.HasValue)
                    {
                        tileElevation = tileElevationRaw.Value;
                    }
                    if (lastElevation != tileElevation)
                    {
                        AddVert(prevDirection, tileElevation);
                        lastElevation = tileElevation;
                    }
                    for (int j = (int)prevDirection + 2; j < (int)nextDirection; j += 2) //Loop through all outside edges
                    {
                        int lastInd = verts.Count;
                        AddVert((HexDirection)j, tileElevation);

                        if (reverseTriangles)
                        {
                            ind.Add(lastInd + 1);
                            ind.Add(lastInd - 2);
                            ind.Add(lastInd - 1);
                            ind.Add(lastInd);
                            ind.Add(lastInd - 2);
                            ind.Add(lastInd + 1);
                        }
                        else
                        {
                            ind.Add(lastInd - 2);
                            ind.Add(lastInd + 1);
                            ind.Add(lastInd - 1);
                            ind.Add(lastInd - 2);
                            ind.Add(lastInd);
                            ind.Add(lastInd + 1);
                        }
                    }
                }
            }

            foreach (var border in borders.OutsideBorders)
            {
                ProcessBorder(border, settings.DistanceFromTileCenterMultiplierOutside, settings.ReverseTriangles);
            }
            if (borders.HoleBorders != null && !settings.DontGenerateInteriorWalls)
            {
                foreach (var border in borders.HoleBorders)
                {
                    ProcessBorder(border, settings.DistanceFromTileCenterMultiplierHole, settings.ReverseTriangles ^ settings.InvertHoleWalls);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            return m;
        }

        private static Mesh WallsGenerateBorderMeshWithNormals(FootprintBorderInfo borders, WallGenerationSettings settings)
        {
            List<Vector3> verts = new List<Vector3>(((borders.OutsideBorders?.Sum((a) => a.Count) + borders.HoleBorders?.Sum((a) => a.Count)) ?? 0) * 4 * 4);//4 sides per tile
            List<Vector2> uvs = new List<Vector2>(verts.Capacity);
            List<Vector3> normals = new List<Vector3>(verts.Capacity);
            List<int> ind = new List<int>(verts.Count * 3 / 2);

            void ProcessBorder(List<SmallHexTile> border, float distanceFromCenterMultiplier, bool reverseTriangles)
            {
                float tileW = HexMetrics.InnerRadius * distanceFromCenterMultiplier;
                float tileH = HexMetrics.OuterRadius * distanceFromCenterMultiplier;
                float lastElevation = float.MinValue;

                for (int i = 0; i < border.Count; i++)
                {
                    var prev = border[(i - 1 + border.Count) % border.Count];//Add border.Count to avoid -1 for first element
                    var cur = border[i];
                    var next = border[(i + 1) % border.Count];
                    var nodePos = cur.Coordinates.ToCenterPosition(addFloatingOriginOffset: !settings.ExcludeFloatingOriginOffset);

                    //Figure out directions of previous and next tiles
                    HexDirection prevDirection;
                    HexDirection nextDirection;
                    if (border.Count == 1) //Only 1 cell needs to be enclosed
                    {
                        prevDirection = HexDirection.E;
                        nextDirection = HexDirection.E + 12 + 1;
                    }
                    else
                    {
                        prevDirection = cur.DirectionOfNeighbor(prev).Value;
                        nextDirection = cur.DirectionOfNeighbor(next).Value;
                        if (nextDirection <= prevDirection)
                        {
                            nextDirection += 12;
                        }
                    }

                    void AddQuad(HexDirection edgeDirection, float tileElevation)
                    {
                        { //Verts that are on the edge of previous tile
                            var vertMul = HexMetrics.VertDirectionMultipliers[((int)edgeDirection + 11) % 12];
                            int lastInd = verts.Count;
                            verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation, vertMul.z * tileH));
                            verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation + settings.WallHeight, vertMul.z * tileH));
                            float uvx = lastInd / 2 * settings.UvScaleX;
                            uvs.Add(new Vector2(uvx, 0));
                            uvs.Add(new Vector2(uvx, 1));
                        }

                        { //Verts that are on the edge of next tile
                            var vertMul = HexMetrics.VertDirectionMultipliers[((int)edgeDirection + 1) % 12];
                            int lastInd = verts.Count;
                            verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation, vertMul.z * tileH));
                            verts.Add(nodePos + new Vector3(vertMul.x * tileW, tileElevation + settings.WallHeight, vertMul.z * tileH));
                            float uvx = lastInd / 2 * settings.UvScaleX;
                            uvs.Add(new Vector2(uvx, 0));
                            uvs.Add(new Vector2(uvx, 1));
                        }
                    }

                    TerrainChunks.TryGetElevation(cur.ParentLargeTile, out int rawElevation);
                    float tileElevation = rawElevation * HexMetrics.ElevationStep;
                    for (int j = (int)prevDirection + 2; j < (int)nextDirection; j += 2) //Loop through all outside edges
                    {
                        int lastInd = verts.Count;
                        AddQuad((HexDirection)j, tileElevation);

                        var vert1 = verts[verts.Count - 3];
                        var vert2 = verts[verts.Count - 2];
                        var vert3 = verts[verts.Count - 1];
                        var normal = Vector3.Cross(vert3 - vert2, vert3 - vert1);
                        normals.Add(normal);
                        normals.Add(normal);
                        normals.Add(normal);
                        normals.Add(normal);

                        if (reverseTriangles)
                        {
                            ind.Add(lastInd + 3);
                            ind.Add(lastInd);
                            ind.Add(lastInd + 1);
                            ind.Add(lastInd + 2);
                            ind.Add(lastInd);
                            ind.Add(lastInd + 3);
                        }
                        else
                        {
                            ind.Add(lastInd);
                            ind.Add(lastInd + 3);
                            ind.Add(lastInd + 1);
                            ind.Add(lastInd);
                            ind.Add(lastInd + 2);
                            ind.Add(lastInd + 3);
                        }
                    }
                }
            }

            foreach (var border in borders.OutsideBorders)
            {
                ProcessBorder(border, settings.DistanceFromTileCenterMultiplierOutside, settings.ReverseTriangles);
            }
            if (borders.HoleBorders != null && !settings.DontGenerateInteriorWalls)
            {
                foreach (var border in borders.HoleBorders)
                {
                    ProcessBorder(border, settings.DistanceFromTileCenterMultiplierHole, settings.ReverseTriangles ^ settings.InvertHoleWalls);
                }
            }

            Mesh m = new Mesh();
            m.SetVertices(verts);
            m.SetUVs(0, uvs);
            m.SetIndices(ind, MeshTopology.Triangles, 0, true);
            m.SetNormals(normals);
            return m;
        }
        #endregion
    }
}
