using System.Collections.Generic;
using System.Diagnostics;
using BitCraft.Spacetime;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Profiling;

namespace BitCraft
{
    /// <summary>The original ground blanket, with tapered paving edges and quadtree distance LOD.</summary>
    internal sealed class GeometrySnowLayer
    {
        private const int MaxChunks = 192;
        private const int TriangleBudget = 120000;
        private const double BuildBudgetMilliseconds = 2;
        private struct Sample { public Vector3 position, normal; public float distance, amount; }
        private struct Cell { public float x, z, size; }
        private sealed class Chunk
        {
            public GameObject gameObject;
            public Mesh mesh;
            public MeshRenderer renderer;
            public int triangles, revision;
        }
        private sealed class BuildJob
        {
            public Vector3Int key;
            public Vector3 position;
            public float size, boundaryDetail;
            public int revision;
            public readonly Stack<Cell> cells = new Stack<Cell>();
            public readonly List<Vector3> paving = new List<Vector3>(); // paved small hex centres
            public readonly Dictionary<Vector2Int, Sample> samples = new Dictionary<Vector2Int, Sample>();
        }
        private readonly Dictionary<Vector3Int, Chunk> chunks = new Dictionary<Vector3Int, Chunk>();
        private readonly List<Vector3Int> selected = new List<Vector3Int>();
        private readonly HashSet<Vector3Int> wanted = new HashSet<Vector3Int>();
        private readonly HashSet<Vector3Int> blocked = new HashSet<Vector3Int>();
        private readonly List<Vector3Int> remove = new List<Vector3Int>();
        private readonly List<Vector3> paving = new List<Vector3>();
        private readonly Dictionary<ulong, Vector3> pavingPositions = new Dictionary<ulong, Vector3>();
        private readonly Dictionary<ulong, Vector3> nextPavingPositions = new Dictionary<ulong, Vector3>();
        private readonly List<Vector3> vertices = new List<Vector3>(8192);
        private readonly List<Vector2> uv = new List<Vector2>(8192);
        private readonly List<Vector3> normals = new List<Vector3>(8192);
        private readonly List<int> triangles = new List<int>(16384);
        private readonly Sample[] clipped = new Sample[4];
        private readonly Stopwatch clock = new Stopwatch();
        private readonly System.Predicate<Vector3Int> hasReadyMesh;
        private BuildJob job;
        private GameObject root;
        private Vector3 origin, lastCenter;
        private Vector2 lodAnchor;
        private bool hasLodAnchor;
        private uint dimension;
        private float nextSelection, nextPaving, nextPavingFallback;
        private int lastPavingCount = -1;
        private int settings, revision, triangleCount;
        internal GeometrySnowLayer() { hasReadyMesh = chunks.ContainsKey; }

        public void Update(GlobalSnowController snow)
        {
            if (root == null)
            {
                root = new GameObject("Geometry Snow (ground layer LOD)") { hideFlags = HideFlags.DontSave };
                root.transform.SetParent(snow.transform, false);
                root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                origin = Shader.GetGlobalVector("_FloatingOriginOffset");
                dimension = Dimensions.CurrentDimensionId;
                TerrainChunkState.ElevationChanged -= OnElevationChanged;
                TerrainChunkState.ElevationChanged += OnElevationChanged;
            }
            if (dimension != Dimensions.CurrentDimensionId)
            { ClearChunks(); dimension = Dimensions.CurrentDimensionId; nextSelection = nextPaving = 0; lastPavingCount = -1; }
            root.SetActive(snow.coverage > 0);
            var configuration = snow.StageConfiguration ^ snow.geometryRadius.GetHashCode() ^ snow.geometryCellSize.GetHashCode() ^ snow.geometryPavingFade.GetHashCode()
                ^ snow.geometryThickness.GetHashCode() ^ snow.geometryHeightVariation.GetHashCode();
            if (configuration != settings)
            { settings = configuration; revision++; blocked.Clear(); job = null; nextSelection = nextPaving = 0; lastPavingCount = -1; }
            // Paving rarely changes: rescan it when tiles are added or removed, with a slow fallback for edits that
            // keep the count, instead of iterating every paved tile each second.
            if (Time.unscaledTime >= nextPaving)
            {
                var pavingCount = SpacetimeService.conn != null ? SpacetimeService.conn.Db.PavedTileState.Count : 0;
                if (pavingCount != lastPavingCount || Time.unscaledTime >= nextPavingFallback)
                {
                    RefreshPaving();
                    lastPavingCount = pavingCount;
                    nextPavingFallback = Time.unscaledTime + 30;
                }
                nextPaving = Time.unscaledTime + 1;
            }
            if (Time.unscaledTime >= nextSelection || (snow.WeatherCenter - lastCenter).sqrMagnitude > 64)
            { Select(snow); nextSelection = Time.unscaledTime + 0.5f; lastCenter = snow.WeatherCenter; }
            Profiler.BeginSample("Snow Ground Layer LOD Build");
            try { Build(snow); }
            finally { Profiler.EndSample(); }
            RetireChunks(snow);
        }

        private void RefreshPaving()
        {
            paving.Clear();
            nextPavingPositions.Clear();
            if (SpacetimeService.conn == null) return;
            foreach (var tile in SpacetimeService.conn.Db.PavedTileState.Iter())
            {
                var location = LocationState.Get(tile.EntityId);
                if (location == null || location.Dimension != dimension) continue;
                var position = location.SmallHexTileCoordinates.ToCenterPosition();
                paving.Add(position);
                nextPavingPositions[tile.EntityId] = position;
                if (!pavingPositions.TryGetValue(tile.EntityId, out var old) || (old - position).sqrMagnitude > 0.0001f)
                { InvalidateAt(position, 7); if (pavingPositions.ContainsKey(tile.EntityId)) InvalidateAt(old, 7); }
            }
            foreach (var pair in pavingPositions) if (!nextPavingPositions.ContainsKey(pair.Key)) InvalidateAt(pair.Value, 7);
            pavingPositions.Clear();
            foreach (var pair in nextPavingPositions) pavingPositions.Add(pair.Key, pair.Value);
        }
        private void Select(GlobalSnowController snow)
        {
            var center = snow.WeatherCenter - origin;
            // Stable selection and a preload ring keep ordinary movement away from LOD boundaries.
            var horizontal = new Vector2(center.x, center.z);
            if (!hasLodAnchor || (horizontal - lodAnchor).sqrMagnitude > 256)
            { lodAnchor = new Vector2(Mathf.Round(center.x / 16) * 16, Mathf.Round(center.z / 16) * 16); hasLodAnchor = true; }
            SelectTiles(lodAnchor, Mathf.Clamp(snow.geometryRadius, 8, 512) + 24, selected);
            selected.Sort((a, b) => TileDistance(a, center).CompareTo(TileDistance(b, center)));
            wanted.Clear();
            for (var i = 0; i < Mathf.Min(MaxChunks, selected.Count); i++) wanted.Add(selected[i]);
            if (job != null && !wanted.Contains(job.key)) job = null;
            RetireChunks(snow);
        }
        internal static void SelectTiles(Vector2 center, float radius, List<Vector3Int> output)
        {
            output.Clear();
            const float rootSize = 128;
            var minX = Mathf.FloorToInt((center.x - radius) / rootSize);
            var maxX = Mathf.FloorToInt((center.x + radius) / rootSize);
            var minZ = Mathf.FloorToInt((center.y - radius) / rootSize);
            var maxZ = Mathf.FloorToInt((center.y + radius) / rootSize);
            for (var z = minZ; z <= maxZ; z++) for (var x = minX; x <= maxX; x++)
                SelectTile(new Vector3Int(x, z, 3), center, radius, output);
        }
        private static void SelectTile(Vector3Int key, Vector2 center, float radius, List<Vector3Int> output)
        {
            var size = TileSize(key);
            var dx = Mathf.Max(0, Mathf.Abs((key.x + 0.5f) * size - center.x) - size * 0.5f);
            var dz = Mathf.Max(0, Mathf.Abs((key.y + 0.5f) * size - center.y) - size * 0.5f);
            var distance = Mathf.Sqrt(dx * dx + dz * dz);
            if (distance > radius) return;
            if (key.z > 0 && distance < size * 0.7f)
            {
                for (var z = 0; z < 2; z++) for (var x = 0; x < 2; x++)
                    SelectTile(new Vector3Int(key.x * 2 + x, key.y * 2 + z, key.z - 1), center, radius, output);
            }
            else output.Add(key);
        }
        private static float TileSize(Vector3Int key) => 16 * (1 << key.z);
        private static float TileDistance(Vector3Int key, Vector3 center)
        {
            var size = TileSize(key);
            var x = (key.x + 0.5f) * size - center.x; var z = (key.y + 0.5f) * size - center.z;
            return x * x + z * z;
        }
        internal static bool Overlaps(Vector3Int a, Vector3Int b)
        {
            var sa = TileSize(a); var sb = TileSize(b);
            return a.x * sa < (b.x + 1) * sb && (a.x + 1) * sa > b.x * sb
                && a.y * sa < (b.y + 1) * sb && (a.y + 1) * sa > b.y * sb;
        }
        internal static bool ReplacementCoverageReady(Vector3Int old, HashSet<Vector3Int> desired, System.Predicate<Vector3Int> ready)
        {
            var overlaps = false;
            foreach (var key in desired)
            {
                if (!Overlaps(old, key)) continue;
                overlaps = true;
                if (!ready(key)) return false;
            }
            return overlaps;
        }
        private void RetireChunks(GlobalSnowController snow)
        {
            remove.Clear();
            var center = snow.WeatherCenter - origin;
            foreach (var pair in chunks)
            {
                if (wanted.Contains(pair.Key)) continue;
                if (!pair.Value.renderer.enabled) { remove.Add(pair.Key); continue; }
                var size = TileSize(pair.Key);
                var dx = Mathf.Max(0, Mathf.Abs((pair.Key.x + 0.5f) * size - center.x) - size * 0.5f);
                var dz = Mathf.Max(0, Mathf.Abs((pair.Key.y + 0.5f) * size - center.z) - size * 0.5f);
                if (dx * dx + dz * dz > (snow.geometryRadius + 24) * (snow.geometryRadius + 24))
                { remove.Add(pair.Key); continue; }
                if (ReplacementCoverageReady(pair.Key, wanted, hasReadyMesh)) remove.Add(pair.Key);
            }
            foreach (var key in remove) RemoveChunk(key);
            if (remove.Count > 0) blocked.Clear();
            // Activate a replacement group only once its old coverage can retire. Rendering
            // both tessellations during construction produces z-fighting that looks like resets.
            var anyOldVisible = false;
            foreach (var old in chunks)
                if (!wanted.Contains(old.Key) && old.Value.renderer.enabled) { anyOldVisible = true; break; }
            foreach (var pair in chunks)
            {
                if (!wanted.Contains(pair.Key)) continue;
                var coveredByOld = false;
                if (anyOldVisible)
                    foreach (var old in chunks)
                        if (!wanted.Contains(old.Key) && old.Value.renderer.enabled && Overlaps(pair.Key, old.Key))
                        { coveredByOld = true; break; }
                pair.Value.renderer.enabled = !coveredByOld;
            }
        }
        private void InvalidateAt(Vector3 position, float radius)
        {
            foreach (var pair in chunks)
            {
                var size = TileSize(pair.Key); var min = new Vector3(pair.Key.x * size, 0, pair.Key.y * size) + origin;
                if (position.x + radius >= min.x && position.x - radius <= min.x + size
                    && position.z + radius >= min.z && position.z - radius <= min.z + size) pair.Value.revision = -1;
            }
            if (job != null && position.x + radius >= job.position.x && position.x - radius <= job.position.x + job.size
                && position.z + radius >= job.position.z && position.z - radius <= job.position.z + job.size) job = null;
            blocked.Clear();
        }
        private void OnElevationChanged(TerrainChunkState oldValue, TerrainChunkState newValue, EventContext context, LargeHexTile tile)
        {
            if (tile.Dimension == dimension) InvalidateAt(tile.ToCenterPosition(), HexMetrics.TerrainOuterRadius * 2);
        }
        private void Build(GlobalSnowController snow)
        {
            if (job == null)
            {
                var center = snow.WeatherCenter - origin;
                Vector3Int? candidate = null;
                var priority = float.MaxValue;
                foreach (var key in selected)
                {
                    if (!wanted.Contains(key) || blocked.Contains(key)) continue;
                    var score = TileDistance(key, center);
                    if (chunks.TryGetValue(key, out var chunk))
                    {
                        if (chunk.revision == revision) continue;
                        score += 1000000;
                    }
                    if (score < priority) { priority = score; candidate = key; }
                }
                if (!candidate.HasValue) return;
                var tile = candidate.Value; var size = TileSize(tile);
                job = new BuildJob { key = tile, size = size, position = new Vector3(tile.x * size, 0, tile.y * size) + origin,
                    boundaryDetail = Mathf.Clamp(snow.geometryCellSize, 0.75f, 4) * (tile.z >= 2 ? 2 : 1), revision = revision };
                var n = Mathf.CeilToInt(16 / Mathf.Clamp(snow.geometryCellSize, 0.75f, 4));
                var spacing = size / n;
                for (var z = 0; z < n; z++) for (var x = 0; x < n; x++)
                    job.cells.Push(new Cell { x = x * spacing, z = z * spacing, size = spacing });
                var margin = HexMetrics.SmallHexTileCorners[0].magnitude + snow.geometryPavingFade;
                foreach (var p in paving)
                    if (p.x >= job.position.x - margin && p.x <= job.position.x + size + margin
                        && p.z >= job.position.z - margin && p.z <= job.position.z + size + margin) job.paving.Add(p);
                vertices.Clear(); uv.Clear(); normals.Clear(); triangles.Clear();
            }
            clock.Restart();
            while (job.cells.Count > 0)
            {
                var cell = job.cells.Pop();
                if (cell.size > job.boundaryDetail && TouchesPaving(cell, snow.geometryPavingFade))
                {
                    var half = cell.size * 0.5f;
                    for (var z = 0; z < 2; z++) for (var x = 0; x < 2; x++)
                        job.cells.Push(new Cell { x = cell.x + half * x, z = cell.z + half * z, size = half });
                }
                else AddCell(cell, snow);
                if (triangles.Count / 3 > 12000) { blocked.Add(job.key); job = null; return; }
                if (clock.Elapsed.TotalMilliseconds >= BuildBudgetMilliseconds) return;
            }
            Commit(snow);
            job = null;
        }
        private bool TouchesPaving(Cell cell, float fade)
        {
            var radius = HexMetrics.SmallHexTileCorners[0].magnitude + fade;
            var x = job.position.x + cell.x; var z = job.position.z + cell.z;
            foreach (var center in job.paving)
                if (center.x + radius >= x && center.x - radius <= x + cell.size
                    && center.z + radius >= z && center.z - radius <= z + cell.size) return true;
            return false;
        }
        private Sample Point(float x, float z, GlobalSnowController snow)
        {
            var key = new Vector2Int(Mathf.RoundToInt(x * 4096), Mathf.RoundToInt(z * 4096));
            if (job.samples.TryGetValue(key, out var cached)) return cached;
            var p = job.position + new Vector3(x, 0, z);
            p.y = HexTerrainUtil.GetPlayerSurfaceElevation(new Vector2(p.x, p.z));
            var distance = PavingDistance(p, job.paving, snow.geometryPavingFade);
            var amount = PavingAmount(distance, snow.geometryPavingFade);
            var tile = LargeHexTile.FromPosition(p, dimension);
            if (TerrainChunks.GetTerrainChunk(tile) == null || TerrainChunks.IsCellSubmerged(tile) || FloatingPlatforms.IsPlatformCell(tile)
                || HexTerrainUtil.GetWaterLevel(new Vector2(p.x, p.z)) > p.y + 0.01f) amount = 0;
            var normal = Vector3.up;
            if (amount > 0)
            {
                // Fixed world-space samples give matching smooth normals across cells and LODs.
                const float e = 0.25f;
                var dx = (SurfaceHeight(p + Vector3.right * e, snow) - SurfaceHeight(p - Vector3.right * e, snow)) / (2 * e);
                var dz = (SurfaceHeight(p + Vector3.forward * e, snow) - SurfaceHeight(p - Vector3.forward * e, snow)) / (2 * e);
                normal = new Vector3(-dx, 1, -dz).normalized;
            }
            var result = new Sample { position = new Vector3(x, p.y + 0.005f, z), distance = distance, amount = amount, normal = normal };
            job.samples.Add(key, result);
            return result;
        }
        internal static float PavingAmount(float distance, float width)
            => Mathf.SmoothStep(0, 1, Mathf.Clamp01(distance / Mathf.Max(0.1f, width)));
        private float SurfaceHeight(Vector3 p, GlobalSnowController snow)
        {
            var ground = HexTerrainUtil.GetPlayerSurfaceElevation(new Vector2(p.x, p.z));
            return ground + Thickness(p, job.paving, snow);
        }
        // Snow depth before the distance fade: thickness, opacity, mound variation, paving taper and ground patches.
        private float Thickness(Vector3 p, List<Vector3> pavingCenters, GlobalSnowController snow)
        {
            var mound = Mathf.Lerp(1 - snow.geometryHeightVariation, 1 + snow.geometryHeightVariation,
                Mound(new Vector2(p.x - origin.x, p.z - origin.z)));
            var amount = PavingAmount(PavingDistance(p, pavingCenters, snow.geometryPavingFade), snow.geometryPavingFade);
            return snow.geometryThickness * snow.coverage * amount * mound * snow.GroundCoverageAt(p);
        }
        internal static float Mound(Vector2 p)
        {
            p *= 0.35f;
            var i = new Vector2(Mathf.Floor(p.x), Mathf.Floor(p.y)); var f = p - i;
            f = new Vector2(f.x * f.x * (3 - 2 * f.x), f.y * f.y * (3 - 2 * f.y));
            return Mathf.Lerp(Mathf.Lerp(Hash(i), Hash(i + Vector2.right), f.x), Mathf.Lerp(Hash(i + Vector2.up), Hash(i + Vector2.one), f.x), f.y);
        }
        private static float Hash(Vector2 p)
        {
            float Frac(float v) => v - Mathf.Floor(v);
            var q = new Vector3(Frac(p.x * 0.1031f), Frac(p.y * 0.1031f), Frac(p.x * 0.1031f));
            var d = Vector3.Dot(q, new Vector3(q.y + 33.33f, q.z + 33.33f, q.x + 33.33f)); q += Vector3.one * d;
            return Frac((q.x + q.y) * q.z);
        }
        internal static float HexDistance(Vector3 p, Vector3 center)
        {
            var positive = false; var negative = false; var distance = float.MaxValue;
            for (var i = 0; i < 6; i++)
            {
                var a = center + HexMetrics.SmallHexTileCorners[i]; var b = center + HexMetrics.SmallHexTileCorners[(i + 1) % 6];
                a.y = b.y = p.y;
                var cross = (b.x - a.x) * (p.z - a.z) - (b.z - a.z) * (p.x - a.x);
                positive |= cross > 0.00001f; negative |= cross < -0.00001f;
                var delta = b - a;
                var t = Mathf.Clamp01(Vector3.Dot(p - a, delta) / Mathf.Max(0.000001f, delta.sqrMagnitude));
                distance = Mathf.Min(distance, Vector3.Distance(p, a + delta * t));
            }
            return positive && negative ? distance : -distance;
        }
        private static float PavingDistance(Vector3 p, List<Vector3> centers, float maximum)
        {
            var distance = maximum;
            var radius = HexMetrics.SmallHexTileCorners[0].magnitude;
            foreach (var center in centers)
            {
                if (Mathf.Abs(p.x - center.x) > radius + maximum || Mathf.Abs(p.z - center.z) > radius + maximum) continue;
                distance = Mathf.Min(distance, HexDistance(p, center));
            }
            return distance;
        }
        private void AddCell(Cell cell, GlobalSnowController snow)
        {
            var a = Point(cell.x, cell.z, snow); var b = Point(cell.x + cell.size, cell.z, snow);
            var c = Point(cell.x + cell.size, cell.z + cell.size, snow); var d = Point(cell.x, cell.z + cell.size, snow);
            if (Mathf.Max(Mathf.Max(a.amount, b.amount), Mathf.Max(c.amount, d.amount)) < 0.0001f) return;
            var low = Mathf.Min(Mathf.Min(a.position.y, b.position.y), Mathf.Min(c.position.y, d.position.y));
            var high = Mathf.Max(Mathf.Max(a.position.y, b.position.y), Mathf.Max(c.position.y, d.position.y));
            if (high - low > cell.size * 1.2f) return;
            AddTriangle(a, c, b); AddTriangle(a, d, c);
            // Hide LOD seams at chunk boundaries without bringing back paving-edge walls.
            if (cell.x < 0.001f) BoundarySkirt(d, a);
            if (cell.z < 0.001f) BoundarySkirt(a, b);
            if (cell.x + cell.size > job.size - 0.001f) BoundarySkirt(b, c);
            if (cell.z + cell.size > job.size - 0.001f) BoundarySkirt(c, d);
        }
        private void BoundarySkirt(Sample a, Sample b)
        {
            if (a.distance < 0 && b.distance < 0 || Mathf.Max(a.amount, b.amount) < 0.001f) return;
            if (a.distance < 0 || b.distance < 0)
            {
                var t = Mathf.Clamp01(a.distance / (a.distance - b.distance));
                var edge = new Sample { position = Vector3.Lerp(a.position, b.position, t), normal = Vector3.Lerp(a.normal, b.normal, t).normalized };
                if (a.distance < 0) a = edge; else b = edge;
            }
            var start = vertices.Count;
            vertices.Add(a.position); vertices.Add(a.position - Vector3.up * 0.02f);
            vertices.Add(b.position - Vector3.up * 0.02f); vertices.Add(b.position);
            var side = Vector3.Cross(b.position - a.position, Vector3.up).normalized;
            normals.Add(side); normals.Add(side); normals.Add(side); normals.Add(side);
            uv.Add(new Vector2(a.amount, 0)); uv.Add(Vector2.zero); uv.Add(Vector2.zero); uv.Add(new Vector2(b.amount, 0));
            triangles.Add(start); triangles.Add(start + 2); triangles.Add(start + 1);
            triangles.Add(start); triangles.Add(start + 3); triangles.Add(start + 2);
        }
        private void AddTriangle(Sample a, Sample b, Sample c)
        {
            // Clip the surface at paving, then let its height taper to zero. No vertical paving skirts.
            var count = 0;
            ClipEdge(c, a, ref count); ClipEdge(a, b, ref count); ClipEdge(b, c, ref count);
            if (count < 3) return;
            var start = vertices.Count;
            for (var i = 0; i < count; i++) { vertices.Add(clipped[i].position); normals.Add(clipped[i].normal); uv.Add(new Vector2(clipped[i].amount, 0)); }
            for (var i = 1; i < count - 1; i++) { triangles.Add(start); triangles.Add(start + i); triangles.Add(start + i + 1); }
        }
        private void ClipEdge(Sample a, Sample b, ref int count)
        {
            var insideA = a.distance >= 0; var insideB = b.distance >= 0;
            if (insideA != insideB)
            {
                var t = Mathf.Clamp01(a.distance / (a.distance - b.distance));
                clipped[count++] = new Sample { position = Vector3.Lerp(a.position, b.position, t), normal = Vector3.Lerp(a.normal, b.normal, t).normalized, distance = 0, amount = 0 };
            }
            if (insideB) clipped[count++] = b;
        }
        private void Commit(GlobalSnowController snow)
        {
            chunks.TryGetValue(job.key, out var chunk);
            var oldCount = chunk != null ? chunk.triangles : 0;
            if (triangleCount - oldCount + triangles.Count / 3 > TriangleBudget)
            { blocked.Add(job.key); return; }
            if (chunk == null)
            {
                var go = new GameObject("Ground snow LOD " + job.key) { hideFlags = HideFlags.DontSave, layer = LayerMask.NameToLayer("Terrain") };
                go.transform.SetParent(root.transform, false); go.AddComponent<MeshFilter>();
                var renderer = go.AddComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = true;
                renderer.enabled = false;
                chunk = new Chunk { gameObject = go, renderer = renderer };
                chunks.Add(job.key, chunk);
            }
            chunk.renderer.sharedMaterial = snow.geometrySnowMaterial;
            chunk.gameObject.transform.position = job.position;
            // Swap only a complete replacement into the renderer; never clear a visible mesh.
            var replacement = new Mesh { name = "Smooth ground snow LOD", hideFlags = HideFlags.DontSave };
            replacement.SetVertices(vertices); replacement.SetNormals(normals); replacement.SetUVs(0, uv); replacement.SetTriangles(triangles, 0);
            var bounds = replacement.bounds; bounds.Expand(new Vector3(0, 4, 0)); replacement.bounds = bounds;
            chunk.gameObject.GetComponent<MeshFilter>().sharedMesh = replacement;
            Object.Destroy(chunk.mesh); chunk.mesh = replacement;
            chunk.revision = job.revision;
            chunk.triangles = triangles.Count / 3; triangleCount += chunk.triangles - oldCount;
        }
        public float SurfaceLift(Vector3 p, GlobalSnowController snow)
        {
            var center = snow.WeatherCenter;
            var distance = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(center.x, center.z));
            var fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(snow.geometryRadius * 0.7f, snow.geometryRadius, distance));
            return fade * Thickness(p, paving, snow);
        }
        public void ShiftOrigin(Vector3 delta)
        {
            origin += delta; lastCenter += delta;
            foreach (var chunk in chunks.Values) chunk.gameObject.transform.position += delta;
            for (var i = 0; i < paving.Count; i++) paving[i] += delta;
            var ids = new List<ulong>(pavingPositions.Keys);
            foreach (var id in ids) pavingPositions[id] += delta;
            if (job != null)
            {
                job.position += delta;
                for (var i = 0; i < job.paving.Count; i++) job.paving[i] += delta;
            }
        }
        private void RemoveChunk(Vector3Int key)
        { var chunk = chunks[key]; triangleCount -= chunk.triangles; chunk.renderer.enabled = false; Object.Destroy(chunk.mesh); Object.Destroy(chunk.gameObject); chunks.Remove(key); }
        private void ClearChunks()
        {
            foreach (var chunk in chunks.Values) { Object.Destroy(chunk.mesh); Object.Destroy(chunk.gameObject); }
            chunks.Clear(); paving.Clear(); pavingPositions.Clear(); nextPavingPositions.Clear(); blocked.Clear(); selected.Clear(); wanted.Clear(); job = null; triangleCount = 0; hasLodAnchor = false;
        }
        public void SetVisible(bool visible) { if (root != null) root.SetActive(visible); }
        public void Dispose() { TerrainChunkState.ElevationChanged -= OnElevationChanged; ClearChunks(); if (root != null) Object.Destroy(root); root = null; }
    }
}
