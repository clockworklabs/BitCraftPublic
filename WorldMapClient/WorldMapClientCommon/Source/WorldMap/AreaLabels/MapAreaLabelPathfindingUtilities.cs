using System.Diagnostics;
using KdTree;
using KdTree.Math;
using QuikGraph;
using QuikGraph.Algorithms;
using QuikGraph.Algorithms.Observers;
using QuikGraph.Algorithms.ShortestPath;
using WorldMapClient.Source.Lib.Utils;
using WorldMapClientCommon.Source.WorldMap.Utilities;

namespace WorldMapClientCommon.Source.WorldMap.AreaLabels
{
    public static class MapAreaLabelPathfindingUtilities
    {
        public static List<Vector2> FindBestCenterlinePath(
            List<Vector2> perimeterNodes,
            UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> originalGraph,
            PathfindingStrategyCode strategy = PathfindingStrategyCode.Longest,
            float boundaryPenaltyFactor = 1f,
            float verticalPenaltyFactor = 1f,
            float straightnessPenaltyFactor = 2f, // default bias
            TimeSpan? maxDuration = null)
        {
            var timeout = maxDuration ?? TimeSpan.FromSeconds(30);
            if (originalGraph == null || perimeterNodes == null || perimeterNodes.Count < 2)
                return GetFarthestPair(perimeterNodes, true);

            var graph = originalGraph;
            if (graph.VertexCount < 2)
                return GetFarthestPair(perimeterNodes, true);

            // Build KD‐tree
            var kdTree = new KdTree<double, VoronoiNode>(2, new DoubleMath());
            foreach (var node in graph.Vertices)
                kdTree.Add([node.Position.x, node.Position.y], node);

            // Map perimeter to graph nodes
            var perimeterIndex = perimeterNodes
                                 .Select((pt, idx) => new
                                 {
                                     idx,
                                     node = kdTree.GetNearestNeighbours([pt.x, pt.y], 1)
                                                  .FirstOrDefault()?.Value
                                 })
                                 .Where(x => x.node != null)
                                 .ToDictionary(x => x.idx, x => x.node!);
            if (perimeterIndex.Count < 2)
                return GetFarthestPair(perimeterNodes, true);

            // Precompute border penalties
            var borderPenalty = graph.Vertices.ToDictionary(
                n => n,
                n =>
                {
                    var minDist = double.MaxValue;
                    for (var i = 0; i < perimeterNodes.Count; i++)
                    {
                        var a = perimeterNodes[i];
                        var b = perimeterNodes[(i + 1) % perimeterNodes.Count];
                        minDist = Math.Min(minDist, DistancePointToSegment(n.Position, a, b));
                    }

                    return 1.0 + boundaryPenaltyFactor / (1.0 + minDist);
                });

            // Base weight fn
            Func<Edge<VoronoiNode>, double> baseWeight = e =>
            {
                var dx = e.Source.Position.x - e.Target.Position.x;
                var dy = e.Source.Position.y - e.Target.Position.y;
                var dist = Math.Sqrt(dx * dx + dy * dy);
                if (dist <= double.Epsilon) return 0;
                var bp = (borderPenalty[e.Source] + borderPenalty[e.Target]) * 0.5;
                var vDelta = Math.Abs(e.Source.Position.y - e.Target.Position.y);
                var vPenalty = 1f + verticalPenaltyFactor * (vDelta / dist);
                var w = dist * bp * vPenalty;
                return double.IsFinite(w) && w > 0 ? w : double.MaxValue;
            };
            var edgeWeights = graph.Edges.ToDictionary(e => e, baseWeight);
            Func<Edge<VoronoiNode>, double> cachedWeight = e => edgeWeights[e];

            // Timeout runner
            List<Vector2> RunWithTimeout(Func<List<Vector2>> action)
            {
                var task = Task.Run(action);
                return task.Wait(timeout)
                    ? task.Result
                    : GetFarthestPair(perimeterNodes, true);
            }

            if (strategy != PathfindingStrategyCode.Longest)
                return RunWithTimeout(() =>
                    FallbackPathForStrategy(
                        perimeterIndex, perimeterNodes, graph, strategy,
                        cachedWeight, borderPenalty, verticalPenaltyFactor, kdTree
                    ));

            // --- Longest‐path with straightness bias ---
            return RunWithTimeout(() =>
            {
                // 1) Euclidean fallback
                var euclid = GetFarthestPair(perimeterNodes, false);
                var A = euclid[0];
                var B = euclid[1];
                var nodeA = kdTree.GetNearestNeighbours([A.x, A.y], 1).First().Value;
                var nodeB = kdTree.GetNearestNeighbours([B.x, B.y], 1).First().Value;

                // 2) Uniform seeds
                const int maxSeeds = 10;
                var k = Math.Min(maxSeeds, perimeterNodes.Count);
                var seeds = Enumerable.Range(0, k)
                                      .Select(i => (int)(i * (perimeterNodes.Count / (double)k)))
                                      .Distinct()
                                      .Select(idx => perimeterIndex[idx])
                                      .ToList();

                // Helpers
                List<Vector2> ComputePath(VoronoiNode s, VoronoiNode t, Func<Edge<VoronoiNode>, double> wFn)
                {
                    var alg = new UndirectedDijkstraShortestPathAlgorithm<VoronoiNode, Edge<VoronoiNode>>(graph, wFn);
                    var pred = new UndirectedVertexPredecessorRecorderObserver<VoronoiNode, Edge<VoronoiNode>>();
                    using (pred.Attach(alg)) alg.Compute(s);
                    if (!pred.TryGetPath(t, out var es)) return [];
                    var p = new List<Vector2> { s.Position };
                    p.AddRange(es.Select(e => e.Target.Position));
                    if (!p.Contains(t.Position)) p.Add(t.Position);
                    return p;
                }

                double PathLen(IReadOnlyList<Vector2> p)
                {
                    double L = 0;
                    for (var i = 1; i < p.Count; i++) L += Vector2.Distance(p[i - 1], p[i]);
                    return L;
                }

                List<Vector2>? best = null;
                var bestScore = double.MinValue;

                foreach (var seed in seeds)
                {
                    // pass1: pure weights
                    var d1 = new UndirectedDijkstraShortestPathAlgorithm<VoronoiNode, Edge<VoronoiNode>>(graph,
                        cachedWeight);
                    var rec1 = new UndirectedVertexDistanceRecorderObserver<VoronoiNode, Edge<VoronoiNode>>(e =>
                        (float)cachedWeight(e));
                    using (rec1.Attach(d1)) d1.Compute(seed);
                    var reach1 = perimeterIndex.Values.Intersect(rec1.Distances.Keys).ToList();
                    if (!reach1.Any()) continue;
                    var farB = reach1.MaxBy(n => rec1.Distances[n]);

                    // pass2: attempt angled weights
                    var d2 = new UndirectedDijkstraShortestPathAlgorithm<VoronoiNode, Edge<VoronoiNode>>(graph,
                        cachedWeight);
                    var rec2 = new UndirectedVertexDistanceRecorderObserver<VoronoiNode, Edge<VoronoiNode>>(e =>
                        (float)cachedWeight(e));
                    var pred2 = new UndirectedVertexPredecessorRecorderObserver<VoronoiNode, Edge<VoronoiNode>>();
                    using (rec2.Attach(d2))
                    using (pred2.Attach(d2))
                        d2.Compute(farB);
                    var reach2 = perimeterIndex.Values.Intersect(rec2.Distances.Keys).ToList();
                    if (!reach2.Any()) continue;
                    var farC = reach2.MaxBy(n => rec2.Distances[n]);

                    // chord direction
                    var chord = (farC.Position - farB.Position);
                    var m = chord.magnitude > 1e-6f ? 1f / chord.magnitude : 0f;
                    var chordDir = new Vector2(chord.x * m, chord.y * m);

                    // define weightedWeight
                    Func<Edge<VoronoiNode>, double> weightedWeight = e =>
                    {
                        var bw = cachedWeight(e);
                        if (!double.IsFinite(bw) || bw <= 0) return bw;
                        var dx = e.Target.Position.x - e.Source.Position.x;
                        var dy = e.Target.Position.y - e.Source.Position.y;
                        var mag = Math.Sqrt(dx * dx + dy * dy);
                        if (mag < 1e-6) return bw;
                        var ed = new Vector2((float)(dx / mag), (float)(dy / mag));
                        var cos = Math.Clamp(Vector2.Dot(ed, chordDir), -1f, 1f);
                        var penalty = 1.0 + straightnessPenaltyFactor * (1.0 - cos);
                        var w2 = bw * penalty;
                        return double.IsFinite(w2) && w2 > 0 ? w2 : bw;
                    };

                    // rerun pass2 with weightedWeight
                    var candidate = ComputePath(farB, farC, weightedWeight);
                    if (candidate.Count < 2)
                    {
                        // fallback to pure graph path
                        candidate = ComputePath(farB, farC, cachedWeight);
                    }

                    // score = length * straightness^factor
                    var L = PathLen(candidate);
                    var D = Vector2.Distance(farB.Position, farC.Position);
                    var straight = D > 0 ? D / L : 0;
                    var score = L * Math.Pow(straight, straightnessPenaltyFactor);

                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = candidate;
                    }
                }

                // final fallback A→B
                var fallback = ComputePath(nodeA, nodeB, cachedWeight);
                if (best == null || PathLen(best) < PathLen(fallback) * 0.8)
                    best = fallback;

                return best != null && best.Count > 0
                    ? best
                    : GetFarthestPair(perimeterNodes, true);
            });
        }

        private static List<Vector2> FallbackPathForStrategy(
            Dictionary<int, VoronoiNode> perimeterIndex,
            List<Vector2> perimeterNodes,
            UndirectedGraph<VoronoiNode, Edge<VoronoiNode>> graph,
            PathfindingStrategyCode strategy,
            Func<Edge<VoronoiNode>, double> weightFunc,
            Dictionary<VoronoiNode, double> borderPenalty,
            float verticalPenaltyFactor,
            KdTree<double, VoronoiNode> kdTree)
        {
            Logger.Info("Using fallback path for strategy.");
            var bestCost = double.MinValue;
            List<Vector2> bestPath = [];

            foreach (var (i, startNode) in perimeterIndex)
            {
                var tryGet = graph.ShortestPathsDijkstra(weightFunc, startNode);

                foreach (var (j, endNode) in perimeterIndex.Where(x => x.Key > i))
                {
                    if (!tryGet(endNode, out var edges))
                        continue;

                    var path = new List<Vector2> { perimeterNodes[i] };
                    path.AddRange(edges.Select(e => e.Target.Position));

                    var cost = FitnessFunction(path, strategy, borderPenalty, verticalPenaltyFactor, kdTree);
                    if (cost > bestCost)
                    {
                        bestCost = cost;
                        bestPath = path;
                    }
                }
            }

            return bestPath.Count > 0
                ? bestPath
                : GetFarthestPair(perimeterNodes, true);
        }

        private static double FitnessFunction(
            List<Vector2> path,
            PathfindingStrategyCode strategy,
            Dictionary<VoronoiNode, double> borderPenalty,
            float verticalPenaltyFactor,
            KdTree<double, VoronoiNode> kdTree)
        {
            if (path.Count < 2)
                return 0;

            var length = path.Zip(path.Skip(1), Vector2.Distance).Sum();
            var verticalChange = path.Zip(path.Skip(1), (a, b) => Math.Abs(b.y - a.y)).Sum();
            var vPenalty = 1 + verticalPenaltyFactor * (verticalChange / length);

            double bPenaltySum = 0;
            foreach (var pt in path)
            {
                var nearest = kdTree.GetNearestNeighbours([ pt.x, pt.y ], 1).First().Value;
                bPenaltySum += borderPenalty[nearest];
            }

            if (strategy == PathfindingStrategyCode.Medium)
            {
                var direct = Vector2.Distance(path.First(), path.Last());
                var sinuosity = length / direct;
                var penalty = Math.Pow(sinuosity, 2);
                return length / (penalty * vPenalty * bPenaltySum);
            }

            if (strategy == PathfindingStrategyCode.Shortest)
            {
                var direct = Vector2.Distance(path.First(), path.Last());
                var sinuosity = length / direct;
                var penalty = Math.Pow(sinuosity, 4);
                return length / (penalty * vPenalty * bPenaltySum);
            }

            return length / (vPenalty * bPenaltySum);
        }

        private static List<Vector2> GetFarthestPair(List<Vector2> points, bool fail)
        {
            if (fail)
            {
                Logger.Info("Pathfinding failed. Finding farthest pair . . .");
            }
            var best = new List<Vector2>();
            if (points == null || points.Count < 2) return best;
            var maxD = double.MinValue;
            Vector2 a = points[0], b = points[1];
            for (var i = 0; i < points.Count; i++)
            for (var j = i + 1; j < points.Count; j++)
            {
                var d = Vector2.Distance(points[i], points[j]);
                if (d > maxD)
                {
                    maxD = d;
                    a = points[i];
                    b = points[j];
                }
            }

            best.Add(a);
            best.Add(b);
            return best;
        }

        private static double DistancePointToSegment(Vector2 p, Vector2 v, Vector2 w)
        {
            var vw = w - v;
            var l2 = vw.sqrMagnitude;
            if (l2 == 0)
                return Vector2.Distance(p, v);
            // project p onto line vw, clamped to [0,1]
            var t = Math.Max(0, Math.Min(1, Vector2.Dot(p - v, vw) / l2));
            var proj = v + t * vw;
            return Vector2.Distance(p, proj);
        }

        public static (Vector2 min, Vector2 max) GetBoundaryBoundingBox(
            List<Vector2> polygon,
            float padding = 0)
        {
            //no polygon points to min/max
            if (!polygon.Any()) return (new Vector2(0, 0), new Vector2(0, 0));

            var minX = polygon.Min(p => p.x) - padding;
            var maxX = polygon.Max(p => p.x) + padding;
            var minY = polygon.Min(p => p.y) - padding;
            var maxY = polygon.Max(p => p.y) + padding;
            return (new Vector2(minX, minY), new Vector2(maxX, maxY));
        }
    }
}