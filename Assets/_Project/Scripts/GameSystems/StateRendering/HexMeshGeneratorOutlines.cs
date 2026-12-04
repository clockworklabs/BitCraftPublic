using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Outline based meshes for footprints: the stake-and-rope fence used for project sites.
    /// Traces the exact outline of the footprint (hex corners on its edge) at each tile's surface elevation.
    /// </summary>
    public static partial class HexMeshGenerator
    {
        private struct OutlineLoop
        {
            public List<Vector3> Points;
            //Hole loops trace the edge of a hole in the footprint, so the footprint is on the other side of the loop
            public bool Hole;
        }

        #region Outline
        /// <summary>
        /// Traces every border loop of the footprint as a closed polyline of hex corners at each tile's surface elevation (+ lift).
        /// Adjacent tiles share corners, so consecutive duplicates are dropped; elevation steps produce two points with the same XZ.
        /// </summary>
        private static List<OutlineLoop> TraceOutlines(FootprintBorderInfo borders, float lift)
        {
            var loops = new List<OutlineLoop>();

            void Trace(List<SmallHexTile> border, bool hole)
            {
                var outline = new List<Vector3>(border.Count * 3);
                float lastElevation = float.MinValue;

                void AddPoint(Vector3 nodePos, HexDirection edgeDirection, float elevation)
                {
                    var vertMul = HexMetrics.VertDirectionMultipliers[((int)edgeDirection + 1) % 12];
                    var point = nodePos + new Vector3(vertMul.x * HexMetrics.InnerRadius, elevation + lift, vertMul.z * HexMetrics.OuterRadius);
                    if (outline.Count == 0 || (outline[outline.Count - 1] - point).sqrMagnitude > 1e-6f)
                    {
                        outline.Add(point);
                    }
                }

                for (int i = 0; i < border.Count; i++)
                {
                    var prev = border[(i - 1 + border.Count) % border.Count];
                    var cur = border[i];
                    var next = border[(i + 1) % border.Count];
                    var nodePos = cur.Coordinates.ToCenterPosition();

                    HexDirection prevDirection;
                    HexDirection nextDirection;
                    if (border.Count == 1)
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

                    var tileElevation = lastElevation;
                    var tileElevationRaw = TerrainChunkState.GetSurfaceElevation(cur) * HexMetrics.ElevationStep;
                    if (tileElevationRaw.HasValue)
                    {
                        tileElevation = tileElevationRaw.Value;
                    }
                    if (tileElevation == float.MinValue)
                    {
                        tileElevation = 0f;
                    }
                    if (lastElevation != tileElevation)
                    {
                        AddPoint(nodePos, prevDirection, tileElevation);
                        lastElevation = tileElevation;
                    }
                    for (int j = (int)prevDirection + 2; j < (int)nextDirection; j += 2)
                    {
                        AddPoint(nodePos, (HexDirection)j, tileElevation);
                    }
                }

                //The loop closes on its first point
                while (outline.Count > 1 && (outline[outline.Count - 1] - outline[0]).sqrMagnitude <= 1e-6f)
                {
                    outline.RemoveAt(outline.Count - 1);
                }
                if (outline.Count >= 3)
                {
                    loops.Add(new OutlineLoop { Points = outline, Hole = hole });
                }
            }

            foreach (var border in borders.OutsideBorders)
            {
                Trace(border, false);
            }
            if (borders.HoleBorders != null)
            {
                foreach (var border in borders.HoleBorders)
                {
                    Trace(border, true);
                }
            }
            return loops;
        }

        private static Vector2 Xz(Vector3 v) => new Vector2(v.x, v.z);

        /// <summary>
        /// For each point of a loop, the XZ direction pointing into the footprint, scaled (mitered) so that offsetting every point by
        /// `miter * d` moves both adjacent segments exactly `d` inwards. Very sharp corners are clamped.
        /// </summary>
        private static Vector2[] LoopMiters(OutlineLoop loop)
        {
            var points = loop.Points;
            int count = points.Count;

            //Orientation of the loop (shoelace): the left normal of a segment points inside a counter-clockwise loop
            float area = 0f;
            var origin = points[0];
            for (int i = 0; i < count; i++)
            {
                var p0 = points[i] - origin;
                var p1 = points[(i + 1) % count] - origin;
                area += p0.x * p1.z - p1.x * p0.z;
            }
            float side = (area > 0f) ^ loop.Hole ? 1f : -1f;

            Vector2 Dir(int i, int step)
            {
                var p = Xz(points[i]);
                for (int k = 1; k < count; k++)
                {
                    var q = Xz(points[((i + step * k) % count + count) % count]);
                    if ((p - q).sqrMagnitude > 1e-6f)
                    {
                        return step > 0 ? (q - p).normalized : (p - q).normalized;
                    }
                }
                return Vector2.right;
            }

            var miters = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var d0 = Dir(i, -1);
                var d1 = Dir(i, 1);
                var n0 = new Vector2(-d0.y, d0.x) * side;
                var n1 = new Vector2(-d1.y, d1.x) * side;
                var miter = n0 + n1;
                miter = miter.sqrMagnitude > 1e-6f ? miter.normalized : n1;
                miters[i] = miter / Mathf.Max(0.35f, Vector2.Dot(miter, n1));
            }
            return miters;
        }
        #endregion

        #region Fence
        [Serializable]
        public struct FenceSettings
        {
            [Tooltip("How far inside the footprint edge the fence stands")]
            public float Inset;
            [Tooltip("Stakes closer than this to the previous one are skipped")]
            public float MinStakeSpacing;
            public float StakeHeight;
            public float StakeRadius;
            [Tooltip("How deep stakes go into the ground (hides gaps on uneven terrain)")]
            public float StakeSink;
            [Tooltip("Max random lean of the stake tops (world units)")]
            public float StakeLean;
            [Tooltip("Heights of the ropes along the stakes, as a fraction of the stake height")]
            public float[] RopeHeights;
            public float RopeRadius;
            [Tooltip("How much ropes sag in their middle, per unit of rope length")]
            public float RopeSag;
            public Color Wood;
            public Color WoodCut;
            public Color Rope;

            public static FenceSettings Default() => new FenceSettings
            {
                Inset = 0.45f,
                MinStakeSpacing = 1.2f,
                StakeHeight = 1.5f,
                StakeRadius = 0.11f,
                StakeSink = 0.4f,
                StakeLean = 0.1f,
                RopeHeights = new[] { 0.78f, 0.42f },
                RopeRadius = 0.035f,
                RopeSag = 0.06f,
                Wood = new Color(0.47f, 0.31f, 0.2f),
                WoodCut = new Color(0.82f, 0.66f, 0.45f),
                Rope = new Color(0.9f, 0.84f, 0.7f),
            };
        }

        /// <summary>
        /// Procedural construction-site fence: wooden stakes along the inside of the footprint outline, linked by sagging ropes that are
        /// tied around each stake. Colours are baked into vertex colours (use a vertex colour shader).
        /// </summary>
        public static Mesh GenerateFenceMesh(IEnumerable<SmallHexTile> footprint, FenceSettings settings)
        {
            var footprintList = new HashSet<SmallHexTile>(footprint);
            lock (ProcessingFootprintShapes)
            {
                try
                {
                    var borders = WallsProcessFootprint(footprintList);
                    return FenceGenerateMesh(TraceOutlines(borders, 0f), settings);
                }
                catch (Exception e)
                {
                    Log.Error("Error while generating fence mesh. See subsequent logs for more details");
                    Log.Exception(e);
                    Log.Error($"{Log.WorldInfo}, input footprint: {footprintList.Aggregate("", (a, b) => a + ", " + b)}");
                    throw;
                }
            }
        }

        public static Mesh GenerateProjectSiteSelectionMesh(IEnumerable<SmallHexTile> footprint, FenceSettings settings)
        {
            var verts = new List<Vector3>();
            var indices = new List<int>();
            foreach (var tile in footprint)
            {
                var center = tile.ToCenterPosition();
                var elevation = (TerrainChunkState.GetSurfaceElevation(tile) ?? 0) * HexMetrics.ElevationStep;
                int first = verts.Count;
                for (int layer = 0; layer < 2; layer++)
                {
                    float y = elevation + (layer == 0 ? -settings.StakeSink : settings.StakeHeight);
                    foreach (var corner in HexMetrics.VertPointyDirectionMultipliers2D)
                        verts.Add(center + new Vector3(corner.x * HexMetrics.InnerRadius, y, corner.y * HexMetrics.OuterRadius));
                }

                for (int i = 1; i < 5; i++)
                {
                    indices.Add(first);
                    indices.Add(first + i + 1);
                    indices.Add(first + i);
                    indices.Add(first + 6);
                    indices.Add(first + 6 + i);
                    indices.Add(first + 6 + i + 1);
                }
                for (int i = 0; i < 6; i++)
                {
                    int next = (i + 1) % 6;
                    indices.Add(first + i);
                    indices.Add(first + next);
                    indices.Add(first + i + 6);
                    indices.Add(first + next);
                    indices.Add(first + next + 6);
                    indices.Add(first + i + 6);
                }
            }

            var mesh = new Mesh();
            if (verts.Count > ushort.MaxValue)
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetIndices(indices, MeshTopology.Triangles, 0, true);
            return mesh;
        }

        private class MeshBuilder
        {
            public readonly List<Vector3> Verts = new(1024);
            public readonly List<Vector3> Normals = new(1024);
            public readonly List<Color> Colors = new(1024);
            public readonly List<int> Indices = new(4096);

            /// <summary>Tube along a polyline, with one ring of `sides` vertices per point.</summary>
            public void Tube(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, Color color, float angleOffset = 0f)
            {
                int first = Verts.Count;
                for (int i = 0; i < path.Count; i++)
                {
                    var tangent = i == 0 ? path[1] - path[0] : i == path.Count - 1 ? path[i] - path[i - 1] : path[i + 1] - path[i - 1];
                    tangent.Normalize();
                    var reference = Mathf.Abs(Vector3.Dot(tangent, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
                    var normal = Vector3.Cross(tangent, reference).normalized;
                    var binormal = Vector3.Cross(normal, tangent);
                    for (int s = 0; s < sides; s++)
                    {
                        var angle = angleOffset + s * Mathf.PI * 2f / sides;
                        var dir = normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle);
                        Verts.Add(path[i] + dir * radii[i]);
                        Normals.Add(dir);
                        Colors.Add(color);
                    }
                }
                for (int i = 0; i < path.Count - 1; i++)
                {
                    for (int s = 0; s < sides; s++)
                    {
                        int a = first + i * sides + s;
                        int b = first + i * sides + (s + 1) % sides;
                        int c = a + sides;
                        int d = b + sides;
                        Indices.Add(a);
                        Indices.Add(c);
                        Indices.Add(b);
                        Indices.Add(b);
                        Indices.Add(c);
                        Indices.Add(d);
                    }
                }
            }

            /// <summary>Flat cap (triangle fan) closing a ring.</summary>
            public void Cap(Vector3 center, Vector3 normal, IReadOnlyList<Vector3> ring, Color color)
            {
                int centerIndex = Verts.Count;
                Verts.Add(center);
                Normals.Add(normal);
                Colors.Add(color);
                for (int i = 0; i < ring.Count; i++)
                {
                    Verts.Add(ring[i]);
                    Normals.Add(normal);
                    Colors.Add(color);
                }
                for (int i = 0; i < ring.Count; i++)
                {
                    Indices.Add(centerIndex);
                    Indices.Add(centerIndex + 1 + (i + 1) % ring.Count);
                    Indices.Add(centerIndex + 1 + i);
                }
            }

            public Mesh ToMesh()
            {
                var m = new Mesh();
                if (Verts.Count > 65000)
                {
                    m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                }
                m.SetVertices(Verts);
                m.SetNormals(Normals);
                m.SetColors(Colors);
                m.SetIndices(Indices, MeshTopology.Triangles, 0, true);
                m.RecalculateBounds();
                return m;
            }
        }

        //Stable pseudo-random value in [0, 1) from a position, so a fence looks the same every time it's rebuilt
        private static float Hash(Vector2 p, float seed)
        {
            var h = Mathf.Sin(Vector2.Dot(p, new Vector2(12.9898f, 78.233f)) + seed * 37.719f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        private static Color Vary(Color c, float t, float amount)
        {
            var k = 1f + (t - 0.5f) * 2f * amount;
            return new Color(c.r * k, c.g * k, c.b * k, c.a);
        }

        private struct Stake
        {
            public Vector3 Base; //On the ground
            public Vector3 Top;
        }

        private static Mesh FenceGenerateMesh(List<OutlineLoop> loops, FenceSettings settings)
        {
            var builder = new MeshBuilder();
            var ropeHeights = settings.RopeHeights ?? Array.Empty<float>();
            const int STAKE_SIDES = 7;
            const int ROPE_SIDES = 5;
            const int ROPE_SEGMENTS = 8;
            var ring = new List<Vector3>(STAKE_SIDES);
            var path = new List<Vector3>(ROPE_SEGMENTS + 1);
            var radii = new List<float>(ROPE_SEGMENTS + 1);

            foreach (var loop in loops)
            {
                //1. Stake positions: loop corners moved inside the footprint, skipping ones too close to the previous stake
                var miters = LoopMiters(loop);
                var stakes = new List<Stake>(loop.Points.Count);
                for (int i = 0; i < loop.Points.Count; i++)
                {
                    var point = loop.Points[i];
                    var xz = Xz(point) + miters[i] * settings.Inset;
                    var basePos = new Vector3(xz.x, point.y, xz.y);
                    if (stakes.Count > 0)
                    {
                        var last = stakes[stakes.Count - 1];
                        if ((Xz(last.Base) - xz).magnitude < settings.MinStakeSpacing)
                        {
                            //Elevation step or tiny segment: keep the higher ground so the stake doesn't float
                            if (basePos.y > last.Base.y)
                            {
                                last.Base.y = basePos.y;
                                stakes[stakes.Count - 1] = last;
                            }
                            continue;
                        }
                    }
                    stakes.Add(new Stake { Base = basePos });
                }
                if (stakes.Count > 2 && (Xz(stakes[stakes.Count - 1].Base) - Xz(stakes[0].Base)).magnitude < settings.MinStakeSpacing)
                {
                    stakes.RemoveAt(stakes.Count - 1);
                }
                if (stakes.Count < 2)
                {
                    continue;
                }

                //2. Stakes: slightly tapered, irregular height and lean, with a lighter cut top
                for (int i = 0; i < stakes.Count; i++)
                {
                    var stake = stakes[i];
                    var key = Xz(stake.Base);
                    var height = settings.StakeHeight * (0.88f + 0.24f * Hash(key, 1));
                    var lean = new Vector3(Hash(key, 2) - 0.5f, 0f, Hash(key, 3) - 0.5f) * (2f * settings.StakeLean);
                    stake.Top = stake.Base + Vector3.up * height + lean;
                    stakes[i] = stake;

                    var bottom = stake.Base + Vector3.down * settings.StakeSink;
                    var rotation = Hash(key, 4) * Mathf.PI;
                    var wood = Vary(settings.Wood, Hash(key, 5), 0.15f);
                    builder.Tube(new[] { bottom, stake.Top }, new[] { settings.StakeRadius * 1.1f, settings.StakeRadius * 0.92f }, STAKE_SIDES, wood, rotation);

                    ring.Clear();
                    var verts = builder.Verts;
                    for (int s = 0; s < STAKE_SIDES; s++)
                    {
                        ring.Add(verts[verts.Count - STAKE_SIDES + s]);
                    }
                    builder.Cap(stake.Top, Vector3.up, ring, Vary(settings.WoodCut, Hash(key, 6), 0.1f));
                }

                //3. Ropes between consecutive stakes (closing the loop), sagging in the middle, tied around each stake
                for (int i = 0; i < stakes.Count; i++)
                {
                    var a = stakes[i];
                    var b = stakes[(i + 1) % stakes.Count];
                    foreach (var fraction in ropeHeights)
                    {
                        var start = Vector3.Lerp(a.Base, a.Top, fraction);
                        var end = Vector3.Lerp(b.Base, b.Top, fraction);
                        var sag = settings.RopeSag * Vector3.Distance(start, end);
                        path.Clear();
                        radii.Clear();
                        for (int s = 0; s <= ROPE_SEGMENTS; s++)
                        {
                            var t = s / (float)ROPE_SEGMENTS;
                            path.Add(Vector3.Lerp(start, end, t) + Vector3.down * (sag * 4f * t * (1f - t)));
                            radii.Add(settings.RopeRadius);
                        }
                        builder.Tube(path, radii, ROPE_SIDES, settings.Rope);
                    }
                }

                //Rope ties: a short band of rope wrapped around each stake at every rope height
                foreach (var stake in stakes)
                {
                    foreach (var fraction in ropeHeights)
                    {
                        var center = Vector3.Lerp(stake.Base, stake.Top, fraction);
                        var axis = (stake.Top - stake.Base).normalized;
                        var tieRadius = settings.StakeRadius * 1.22f;
                        var halfHeight = settings.RopeRadius * 1.8f;
                        builder.Tube(new[] { center - axis * halfHeight, center + axis * halfHeight }, new[] { tieRadius, tieRadius }, STAKE_SIDES, settings.Rope);
                    }
                }
            }

            return builder.ToMesh();
        }
        #endregion
    }
}