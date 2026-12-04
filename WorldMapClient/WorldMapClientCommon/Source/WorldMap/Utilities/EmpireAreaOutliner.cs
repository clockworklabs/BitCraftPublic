
using BitCraft;
using BitCraft.Spacetime;
using Clipper2Lib;
using WorldMapClient.Source.Lib.Utils;
using EmpireChunkState = BitCraft.Global.EmpireChunkState;

namespace WorldMapClientCommon.Source.WorldMap.Utilities;

public static class EmpireAreaOutliner
{
    public static List<LargeHexTile> GetAreaOutline(List<EmpireArea.EmpireArea> allAreas)
    {
        var areaList = allAreas.ToList();
        var N = areaList.Count;

        // 1) Find which chunks are owned (have a single owner)
        var owned = new HashSet<ulong>(
            areaList
                .SelectMany(a => a.ChunkIndexes)
                .Where(ci => EmpireChunkState.GetEmpireForChunk(ci) != 0)
        );

        // 2) Build candidate edges *only* between owned chunks
        var edges = new List<(int ai, int bi, ulong ci, ulong cj, int dist)>();
        for (var a = 0; a < N; a++)
        for (var b = a + 1; b < N; b++)
        {
            var bestDist = int.MaxValue;
            ulong bestCi = 0, bestCj = 0;
            foreach (var ci in areaList[a].ChunkIndexes.Where(owned.Contains))
            foreach (var cj in areaList[b].ChunkIndexes.Where(owned.Contains))
            {
                var ca = TerrainChunkState.Get(ci);
                var cb = TerrainChunkState.Get(cj);
                var d = Math.Abs(ca.ChunkX - cb.ChunkX) + Math.Abs(ca.ChunkZ - cb.ChunkZ);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestCi = ci;
                    bestCj = cj;
                }
            }

            if (bestDist < int.MaxValue)
                edges.Add((a, b, bestCi, bestCj, bestDist));
        }

        edges.Sort((e, f) => e.dist.CompareTo(f.dist));

        // 3) Kruskal over those edges
        var uf = new UnionFind(N);
        var connections = new List<(ulong ci, ulong cj)>();
        foreach (var (a, b, ci, cj, _) in edges)
            if (uf.Union(a, b))
                connections.Add((ci, cj));

        // 4) Seed with all owned chunks in each area
        var allConnectedChunks = new HashSet<ulong>(
            areaList.SelectMany(a => a.ChunkIndexes.Where(owned.Contains))
        );

        // 5) BFS‐connect along the MST edges, but never leave owned territory
        foreach (var (startCi, endCi) in connections)
        {
            foreach (var c in FindChunkPath(startCi, endCi, owned))
                allConnectedChunks.Add(c);
        }

        // 6) Get the final outline
        return GetCornerLoop(allConnectedChunks, TerrainChunkState.Width, Dimensions.CurrentDimensionId);
    }

    private static List<ulong> FindChunkPath(ulong start, ulong goal, HashSet<ulong> allowed)
    {
        var q = new Queue<ulong>();
        var prev = new Dictionary<ulong,ulong> {{ start, start }};
        q.Enqueue(start);

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == goal) break;
            if (!TerrainChunkState.TryGet(cur, out var chunk)) continue;
            
            foreach (var (dx, dz) in new[] { (1,0),(-1,0),(0,1),(0,-1) })
            {
                int nx = chunk.ChunkX + dx, nz = chunk.ChunkZ + dz;
                if (!TerrainChunkState.TryGet(nx, nz, Dimensions.CurrentDimensionId, out var nbr)) 
                    continue;
                if (!allowed.Contains(nbr.ChunkIndex)) 
                    continue;                    // skip unowned
                if (!prev.TryAdd(nbr.ChunkIndex, cur)) 
                    continue;
                q.Enqueue(nbr.ChunkIndex);
            }
        }

        // reconstruct
        var path = new List<ulong>();
        if (!prev.ContainsKey(goal)) return path;
        for (var at = goal; ; at = prev[at])
        {
            path.Add(at);
            if (at == start) break;
        }
        path.Reverse();
        return path;
    }

    public static List<LargeHexTile> GetCornerLoop(
        HashSet<ulong> allConnectedChunks,
        int chunkSize,
        uint dimension
    ) {
        // 1) Build one Path64 per chunk
        var subject = new Paths64();
        foreach (var ci in allConnectedChunks) {
            var chunk = TerrainChunkState.Get(ci);
            var x0 = (long)chunk.ChunkX * chunkSize;
            var y0 = (long)chunk.ChunkZ * chunkSize;
            var x1 = x0 + chunkSize;
            var y1 = y0 + chunkSize;

            subject.Add([
                new Point64(x0, y0),
                new Point64(x1, y0),
                new Point64(x1, y1),
                new Point64(x0, y1)
            ]);
        }

        // 2) Union them
        //    FillRule.NonZero ≈ pftNonZero in Clipper v1
        var solution = Clipper.Union(subject, FillRule.NonZero);

        if (solution.Count == 0)
            return [];

        // 3) Pick the outermost ring (largest absolute area)
        var outer = solution
                    .OrderByDescending(path => Math.Abs(Clipper.Area(path)))
                    .First();

        // 4) Convert back to your LargeHexTile + close the loop
        var loop = outer
                   .Select(pt => new LargeHexTile(
                       new OffsetCoordinates((int)pt.X, (int)pt.Y, dimension)))
                   .ToList();

        if (!loop[0].Equals(loop.Last()))
            loop.Add(loop[0]);

        return loop;
    }

    class UnionFind(int n)
    {
        int[] p = Enumerable.Range(0, n).ToArray(), r = new int[n];
        private int Find(int x) => p[x] == x ? x : (p[x] = Find(p[x]));

        public bool Union(int a, int b)
        {
            a = Find(a);
            b = Find(b);
            if (a == b) return false;
            if (r[a] < r[b]) p[a] = b;
            else if (r[b] < r[a]) p[b] = a;
            else
            {
                p[b] = a;
                r[a]++;
            }

            return true;
        }
    }
}