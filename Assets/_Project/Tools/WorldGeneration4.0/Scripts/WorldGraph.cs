using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using BitCraft.WorldGeneration_4_0.Biomes;
using BitCraft.WorldGeneration_4_0.Buildings;
using BitCraft.WorldGeneration_4_0.Resources;
using lisandroct.Core.Utils;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace BitCraft.WorldGeneration_4_0
{
    public class WorldGraph
    {
        public WorldDefinition WorldDefinition { get; set; }

        private HexGraph<TerrainNode> TerrainGraph { get; }
        private HexGraph<EntityNode> EntitiesGraph { get; }
        public static List<River> Rivers { get; set; }
        public static List<Lake> Lakes;
        public static Dictionary<TerrainNode, float> pathfindingCostsByLakeNode;

        public int TerrainCount => TerrainGraph.Count;
        public int EntitiesCount => EntitiesGraph.Count;

        public WorldGraph()
        {
        }

        public WorldGraph(WorldDefinition worldDefinition)
        {
            WorldDefinition = worldDefinition;

            var terrainWidth = WorldDefinition.TerrainChunkWidth * WorldDefinition.Size.x;
            var terrainDepth = WorldDefinition.TerrainChunkHeight * WorldDefinition.Size.y;
            TerrainGraph = new HexGraph<TerrainNode>(terrainWidth, terrainDepth);

            var width = terrainWidth * 3;
            var depth = terrainDepth * 3;
            EntitiesGraph = new HexGraph<EntityNode>(width, depth);
            Rivers = new List<River>();

            ComputeTerrainGraph(worldDefinition, TerrainGraph);
            SetupEntitiesGraph(TerrainGraph, EntitiesGraph);
        }

        public int GetTerrainIndex(HexCoordinates coordinates) => TerrainGraph.GetIndex(coordinates);
        public TerrainNode GetTerrainNode(int index) => TerrainGraph.Get(index);

        public int GetEntityIndex(HexCoordinates coordinates) => EntitiesGraph.GetIndex(coordinates);
        public EntityNode GetEntityNode(int index) => EntitiesGraph.Get(index);

        public void ComputeTerrainGraph(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
            ComputeTerrainTypes(worldDefinition, graph);
            ComputeTerrainDistances(worldDefinition, graph);
            SetElevation(worldDefinition, graph);
            ComputeNoiseBasedLakes(worldDefinition, graph);
            ComputeRivers(worldDefinition, graph);
            ComputeBiomeDensityAndEncodeBiomes(worldDefinition, graph);
        }

        public static void ComputeTerrainTypes(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
#if UNITY_EDITOR
            EditorUtility.DisplayProgressBar(
                "World Generation",
                "Compute Terrain Types",
                0.0f);
#endif
            var worldMap = worldDefinition.WorldMap;

            for (int i = 0, n = graph.Count; i < n; i++)
            {
                var node = graph.Get(i);

                var position = node.WorldPosition;

                node.Type = worldMap.IsWater(position, false) ? TerrainNode.NodeType.Lake : TerrainNode.NodeType.Land;
            }

            graph.FloodFill(0, node => node.Type == TerrainNode.NodeType.Lake, node => node.Type = TerrainNode.NodeType.Sea);
        }

        public static void SetElevation(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
            var worldMap = worldDefinition.WorldMap;
            var biomesMap = worldDefinition.BiomesMap;
            var mountainsMap = worldDefinition.MountainsMap;

            CalculateTerrainElevation();
            CalculateWaterLevel();
            ExtendWaterLevel();
            CalculateWaterElevation();

            void CalculateTerrainElevation()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Calculate Terrain Elevation",
                        0.0f);
#endif
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);

                    var position = node.WorldPosition;

                    var noise = worldMap.GetNoise(position);

                    if (node.Water)
                    {
                        continue;
                    }

                    var landCurveT = Mathf.Lerp(node.DistanceToSeaRelative, noise, worldDefinition.NoiseInfluence);
                    var fromLandCurve = Mathf.Max(0, worldDefinition.LandCurve.Evaluate(landCurveT));

                    var offset = node.Coordinates.ToOffsetCoordinates();

                    var fromPeaks = 0f;
                    var noiseMultiplier = 1f;
                    for (int k = 0, l = mountainsMap.Count; k < l; k++)
                    {
                        var mountain = mountainsMap[k];

                        var radius = mountain.radius;
                        var sqrRadius = radius * radius;

                        var toCenter = position - mountain.center;
                        if (toCenter.sqrMagnitude >= sqrRadius)
                        {
                            continue;
                        }

                        var peakPosition = mountain.center + mountain.peakOffset;
                        var outerEdge = PointOnCircumference(peakPosition, position, mountain.center, radius);

                        var t = (peakPosition - position).magnitude / (peakPosition - outerEdge).magnitude;

                        var mountainCurveT = Mathf.Lerp(1 - t, noise, worldDefinition.NoiseInfluence * Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.3f));

                        fromPeaks = Mathf.Max(fromPeaks, mountain.shape.Evaluate(mountainCurveT) * mountain.height);
                        noiseMultiplier = Mathf.Min(noiseMultiplier, Mathf.Pow(t, 0.3f));
                    }

                    var s = 0f;
                    var fromBiome = 0f;
                    var biomeNoise = 0f;
                    for (int j = 0, m = node.BiomesMultipliers.Length; j < m; j++)
                    {
                        var biome = biomesMap.GetBiome(j);
                        if (biome == null)
                        {
                            continue;
                        }

                        var multiplier = node.BiomesMultipliers[j];
                        if (multiplier <= 0)
                        {
                            continue;
                        }


                        var distanceToSeaCurveT = Mathf.Lerp(node.DistanceToSeaRelative, noise, worldDefinition.NoiseInfluence);
                        var distanceToSeaCurve = Mathf.RoundToInt(Mathf.Max(0, biome.DistanceToSeaCurve.Evaluate(distanceToSeaCurveT)));

                        var distanceToBiomeCurveT = Mathf.Lerp(node.Biomes == j ? node.DistanceToDifferentBiomesRelative : 0, noise, worldDefinition.NoiseInfluence);

                        var distanceToBiomeCurve = Mathf.RoundToInt(Mathf.Max(0, biome.DistanceToBiomesCurve.Evaluate(distanceToBiomeCurveT)));

                        var fromBiomeNoise = biome.GetElevationFromNoiseLayers(offset.X, offset.Z);

                        fromBiomeNoise *= biome.NoiseSeaMultiplier.Evaluate(node.DistanceToWaterRelative);

                        s += multiplier;
                        fromBiome += (distanceToSeaCurve + distanceToBiomeCurve) * multiplier;
                        biomeNoise += fromBiomeNoise * multiplier;
                    }

                    fromBiome /= s;
                    biomeNoise /= s;

                    var elevation = Mathf.Max(fromLandCurve + fromBiome, fromPeaks) + biomeNoise * noiseMultiplier;

                    if (elevation < 0)
                    {
                        elevation *= Mathf.Pow(node.DistanceToSeaRelative, 0.5f);
                    }

                    if (biomesMap.GetBiome((int)node.Biomes).Terracing)
                    {
                        elevation = Terrace(elevation);
                    }

                    node.Elevation = (short)Mathf.Clamp(worldDefinition.SeaLevel + elevation, 0, short.MaxValue);
                }

                float Terrace(float elevation)
                {
                    var elevationAboveSeaLevel = elevation - worldDefinition.SeaLevel;
                    var roundFactor = elevationAboveSeaLevel < 16 ? 4f : elevationAboveSeaLevel < 32 ? 8f : 16f;
                    var downscaled = elevation / roundFactor;
                    var deci = downscaled - Mathf.Floor(downscaled);

                    if (deci < 0.6f && deci > 0.4f)
                    {
                        elevation = downscaled * roundFactor;
                    }
                    else
                    {
                        elevation = Mathf.Round(downscaled) * roundFactor;
                    }

                    return elevation;
                }

                static Vector2 PointOnCircumference(Vector2 peakPosition, Vector2 p, Vector2 center, float radius)
                {
                    var dp = p - peakPosition;

                    var a = dp.sqrMagnitude;
                    if (Mathf.Abs(a) < float.Epsilon)
                    {
                        return Vector2.negativeInfinity;
                    }

                    var b = 2 * (dp.x * (peakPosition.x - center.x) + dp.y * (peakPosition.y - center.y));
                    var c = center.x * center.x + center.y * center.y;
                    c += peakPosition.sqrMagnitude;
                    c -= 2 * Vector2.Dot(center, peakPosition);
                    c -= radius * radius;
                    var bb4ac = b * b - 4 * a * c;
                    if (bb4ac < 0)
                    {
                        return Vector2.negativeInfinity;
                    }

                    var mu1 = (-b + Mathf.Sqrt(bb4ac)) / (2 * a);
                    var mu2 = (-b - Mathf.Sqrt(bb4ac)) / (2 * a);

                    var int0 = new Vector2(peakPosition.x + mu1 * (p.x - peakPosition.x), peakPosition.y + mu1 * (p.y - peakPosition.y));
                    var int1 = new Vector2(peakPosition.x + mu2 * (p.x - peakPosition.x), peakPosition.y + mu2 * (p.y - peakPosition.y));

                    var d0 = int0 - p;
                    var d1 = int0 - peakPosition;
                    return d0.sqrMagnitude < d1.sqrMagnitude ? int0 : int1;
                }
            }

            void CalculateWaterLevel()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Calculate Water Level",
                        0.0f);
#endif
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);

                    switch (node.Type)
                    {
                        case TerrainNode.NodeType.Lake:
                            var min = short.MaxValue;
                            for (var j = 0; j < 6; j++)
                            {
                                var neighborIndex = graph.GetNeighbour(i, j);
                                if (neighborIndex < 0)
                                {
                                    continue;
                                }

                                var neighbor = graph.Get(neighborIndex);
                                if (neighbor.Type != TerrainNode.NodeType.Land)
                                {
                                    continue;
                                }

                                if (neighbor.Elevation < min)
                                {
                                    min = neighbor.Elevation;
                                }
                            }

                            node.WaterLevel = min;

                            break;
                        case TerrainNode.NodeType.Sea:
                            node.WaterLevel = worldDefinition.SeaLevel;
                            break;
                    }
                }

                graph.MinFloodFillAllAreas(node => node.Type == TerrainNode.NodeType.Lake,
                                           node => node.WaterLevel,
                                           (node, value) => node.WaterLevel = (byte)value);
            }

            void ExtendWaterLevel()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Extend Water Level",
                        0.0f);
#endif
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);

                    if (node.Water)
                    {
                        continue;
                    }

                    for (var j = 0; j < 6; j++)
                    {
                        var neighborIndex = graph.GetNeighbour(i, j);
                        if (neighborIndex < 0)
                        {
                            continue;
                        }

                        var neighbor = graph.Get(neighborIndex);
                        if (!neighbor.Water)
                        {
                            continue;
                        }

                        if (neighbor.WaterLevel > node.WaterLevel)
                        {
                            node.WaterLevel = neighbor.WaterLevel;
                        }
                    }
                }
            }

            void CalculateWaterElevation()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Calculate Water Elevation",
                        0.0f);
#endif
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);

                    if (!node.Water)
                    {
                        continue;
                    }

                    var position = node.WorldPosition;
                    var noise = worldMap.GetNoise(position, false);

                    if (node.Type == TerrainNode.NodeType.Sea)
                    {
                        node.Elevation = (short)Mathf.Lerp(0, worldDefinition.SeaLevel, noise);
                        continue;
                    }

                    var s = 0f;
                    var maxLakeDepth = 0f;
                    for (int j = 0, m = node.BiomesMultipliers.Length; j < m; j++)
                    {
                        var biome = biomesMap.GetBiome(j);
                        if (biome == null)
                        {
                            continue;
                        }

                        var multiplier = node.BiomesMultipliers[j];
                        if (multiplier < 0)
                        {
                            continue;
                        }

                        s += multiplier;
                        maxLakeDepth += biome.MaxLakeDepth * multiplier;
                    }

                    maxLakeDepth /= s;


                    node.Elevation = (short)(node.WaterLevel + Mathf.Lerp(-maxLakeDepth, 0, Mathf.Pow(noise, 3f)));
                }
            }
        }

        public static void ComputeNoiseBasedLakes(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
            var biomesMap = worldDefinition.BiomesMap;

            ComputeDepth();
            FlattenFloor();
            ApplyDepthAndSetWaterLevel();

            // Traverse the graph, sample the lake noise and calculate the depth if the noise is above the threshold 
            void ComputeDepth()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Compute Lake Depth",
                        0.0f);
#endif

                for (var i = 0; i < graph.Count; i++)
                {
                    var node = graph.Get(i);
                    if (node.Type != TerrainNode.NodeType.Land)
                    {
                        continue;
                    }

                    var multiplierTotal = 0f;
                    var lakeDepthTotal = 0f;

                    for (var j = 0; j < node.BiomesMultipliers.Length; j++)
                    {
                        var multiplier = node.BiomesMultipliers[j];
                        if (multiplier < 0)
                        {
                            continue;
                        }

                        var biome = biomesMap.GetBiome(j);
                        if (biome == null || biome.LakeNoise.Seed == 0)
                        {
                            continue;
                        }

                        var offsetCoordinates = node.Coordinates.ToOffsetCoordinates();
                        var lakeNoise = 1f - biome.GetLakeNoise(offsetCoordinates.X, offsetCoordinates.Z);
                        if (lakeNoise < biome.LakeNoiseThreshold)
                        {
                            continue;
                        }

                        var normalizedLakeNoise = Mathf.InverseLerp(biome.LakeNoiseThreshold, 1f, lakeNoise);
                        var smoothedLakeNoise = Mathf.Lerp(lakeNoise, normalizedLakeNoise, biome.LakeDepthSmoothing);

                        multiplierTotal += multiplier;
                        lakeDepthTotal += smoothedLakeNoise * biome.LakeDepthMultiplier * multiplier;
                    }

                    if (lakeDepthTotal != 0f)
                    {
                        node.LakeDepth = (short)Mathf.RoundToInt(lakeDepthTotal / multiplierTotal);
                    }
                }
            }

            // Flatten the lake floors by setting it to the lowest possible elevation
            void FlattenFloor()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Flatten Lake Floor",
                        0.0f);
#endif

                graph.MinFloodFillAllAreas(node => node.LakeDepth != 0,
                                           node => node.Elevation,
                                           (node, elevation) => node.Elevation = (short)elevation);
            }

            // Traverse the graph, apply the previously calculated lakeDepth and create barriers around the lake when needed
            void ApplyDepthAndSetWaterLevel()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Apply Lake Depth And Set Water Level",
                        0.0f);
#endif

                for (var i = 0; i < graph.Count; i++)
                {
                    var node = graph.Get(i);
                    if (node.LakeDepth == 0)
                    {
                        continue;
                    }

                    for (var j = 0; j < 6; j++)
                    {
                        var neighborIndex = graph.GetNeighbour(i, j);
                        if (neighborIndex < 0)
                        {
                            continue;
                        }

                        var neighbor = graph.Get(neighborIndex);
                        if (neighbor.LakeDepth != 0)
                        {
                            continue;
                        }

                        if (neighbor.Type == TerrainNode.NodeType.Sea)
                        {
                            var createLakeOceanBarrier = false;

                            for (var k = 0; k < node.BiomesMultipliers.Length; k++)
                            {
                                var multiplier = node.BiomesMultipliers[k];
                                if (multiplier < 0)
                                {
                                    continue;
                                }

                                var biome = biomesMap.GetBiome(k);
                                if (biome != null && biome.LakeSeaBarriers)
                                {
                                    createLakeOceanBarrier = true;
                                    break;
                                }
                            }

                            if (createLakeOceanBarrier)
                            {
                                var elevation = node.Elevation > neighbor.WaterLevel ? node.Elevation : neighbor.WaterLevel;
                                neighbor.Elevation = elevation;
                                neighbor.WaterLevel = elevation;
                                continue;
                            }
                        }

                        //Prevent neighbor's water from flowing into the lake
                        if (node.Elevation < neighbor.WaterLevel)
                        {
                            neighbor.Elevation = neighbor.WaterLevel;
                            continue;
                        }

                        //Prevent the lake's water from flowing into neighbors
                        if (node.Elevation > neighbor.Elevation && node.Elevation > neighbor.WaterLevel)
                        {
                            neighbor.Elevation = node.Elevation;
                            neighbor.WaterLevel = node.Elevation;
                            continue;
                        }

                        //Water shader requires the WaterLevel of neighbors to be equal or a seam will be visible
                        neighbor.WaterLevel = node.Elevation;
                    }

                    node.WaterLevel = node.Elevation;
                    node.Elevation -= node.LakeDepth;
                    node.Type = TerrainNode.NodeType.Lake;
                }
            }
        }

        public static void ComputeRivers(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
            var biomesMap = worldDefinition.BiomesMap;
            var riverGenerationSettingsCache = new Dictionary<TerrainNode, RiverGenerationSettings>();
            Lakes = new List<Lake>();

            FindLakes();
            ComputeRivers();

            void FindLakes()
            {
#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Find Lakes",
                        0.0f);
#endif

                FindLakes();
                FilterLakes();

                // Traverse the graph looking for lake nodes that are at the border and group them by lake
                void FindLakes()
                {
                    var visited = new HashSet<int>(graph.Count);

                    for (var i = 0; i < graph.Count; i++)
                    {
                        FindLakeBorder(i, false);
                    }

                    void FindLakeBorder(int nodeIndex, bool isRecursive)
                    {
                        if (visited.Contains(nodeIndex))
                        {
                            return;
                        }

                        visited.Add(nodeIndex);

                        var node = graph.Get(nodeIndex);
                        var riverGenerationSettings = GetRiverGenerationSettings(node);
                        if (riverGenerationSettings == null || !IsLakeBorder(node))
                        {
                            return;
                        }

                        if (isRecursive)
                        {
                            var lastLake = Lakes[^1];
                            lastLake.BorderNodes.Add(node);
                            lastLake.MinCircumference = Mathf.Min(lastLake.MinCircumference, riverGenerationSettings.MinLakeCircumference);
                        }
                        else
                        {
                            var lake = new Lake
                            {
                                BorderNodes = new List<TerrainNode> { node },
                                MinCircumference = riverGenerationSettings.MinLakeCircumference,
                                NodeId = nodeIndex,
                                Id = Lakes.Count()
                            };
                            Lakes.Add(lake);
                        }

                        foreach (var hexCoordinates in node.Coordinates.ImmediateNeighbors)
                        {
                            var neighborIndex = graph.GetIndex(hexCoordinates);
                            if (neighborIndex != -1)
                            {
                                FindLakeBorder(neighborIndex, true);
                            }
                        }
                    }

                    bool IsLakeBorder(TerrainNode node)
                    {
                        // Whenever we decide what to do with existing lakes, this should become NodeType.Lake
                        if (node.LakeDepth == 0)
                        {
                            return false;
                        }

                        foreach (var hexCoordinates in node.Coordinates.ImmediateNeighbors)
                        {
                            var neighborIndex = graph.GetIndex(hexCoordinates);
                            if (neighborIndex == -1)
                            {
                                continue;
                            }

                            var neighbor = graph.Get(neighborIndex);
                            if (neighbor.LakeDepth == 0)
                            {
                                return true;
                            }
                        }

                        return false;
                    }
                }

                // Remove any lakes from the list that don't meet the minimum circumference criterium
                void FilterLakes()
                {
                    for (var i = Lakes.Count - 1; i >= 0; i--)
                    {
                        var lake = Lakes[i];

                        if (lake.BorderNodes.Count >= lake.MinCircumference)
                        {
                            continue;
                        }

                        Lakes.RemoveAt(i);
                    }
                }
            }

            void ComputeRivers()
            {
                Rivers = new List<River>();

#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Compute Rivers",
                        0.0f);
#endif

                var pathFinderState = new PathFinder<TerrainNode>.PathFinderState();

                ComputeRiverCombinations();
                FilterRivers();
                ComputeRiverPaths();
                ApplyRiverSegments();

                // For each lake, create a river that connects it to every other lake and determine the shortest river length so we can use it in the minimum-spanning-tree algorithm
                void ComputeRiverCombinations()
                {
                    pathfindingCostsByLakeNode = new Dictionary<TerrainNode, float>();
                    GetLakeNodePathfindingCosts();

                    for (var i = 0; i < Lakes.Count; i++)
                    {
                        var localRiverCount = 0;

                        for (var j = i + 1; j < Lakes.Count; j++)
                        {
                            var lowestCosts = float.MaxValue;
                            var river = new River
                            {
                                SourceLakeIndex = i,
                                TargetLakeIndex = j,
                                Length = int.MaxValue,
                                SourceLakeId = Lakes[i].NodeId,
                            };

                            foreach (var sourceLakeNode in Lakes[i].BorderNodes)
                            {
                                foreach (var targetLakeNode in Lakes[j].BorderNodes)
                                {
                                    if (!pathfindingCostsByLakeNode.TryGetValue(sourceLakeNode, out var sourcePathfindingCosts) ||
                                        !pathfindingCostsByLakeNode.TryGetValue(targetLakeNode, out var targetPathfindingCosts))
                                    {
                                        continue;
                                    }

                                    var distance = sourceLakeNode.Coordinates.DistanceTo(targetLakeNode.Coordinates);
                                    var totalCosts = sourcePathfindingCosts + targetPathfindingCosts + distance;

                                    if (totalCosts >= lowestCosts)
                                    {
                                        continue;
                                    }

                                    lowestCosts = totalCosts;
                                    river.SourceNode = sourceLakeNode;
                                    river.TargetNode = targetLakeNode;
                                    river.Length = distance;
                                }
                            }

                            river.Id = Rivers.Count();
                            river.LocalId = localRiverCount;
                            Rivers.Add(river);
                            localRiverCount++;
                        }
                    }

                    // Instead of just taking the shortest path from lake to lake, we want to take the pathfinding-costs into account
                    void GetLakeNodePathfindingCosts()
                    {
                        foreach (var lake in Lakes)
                        {
                            foreach (var lakeNode in lake.BorderNodes)
                            {
                                var riverGenerationSettings = GetRiverGenerationSettings(lakeNode);
                                if (riverGenerationSettings == null)
                                {
                                    continue;
                                }

                                foreach (var hexCoordinates in lakeNode.Coordinates.ImmediateNeighbors)
                                {
                                    var neighborIndex = graph.GetIndex(hexCoordinates);
                                    if (neighborIndex == -1)
                                    {
                                        continue;
                                    }

                                    var neighbor = graph.Get(neighborIndex);
                                    if (neighbor.Type != TerrainNode.NodeType.Land)
                                    {
                                        continue;
                                    }

                                    var elevationDifference = neighbor.Elevation - lakeNode.Elevation;
                                    var pathfindingCosts = Mathf.Max(1f, riverGenerationSettings.GetPathFindingCosts(elevationDifference));

                                    if (pathfindingCostsByLakeNode.TryGetValue(lakeNode, out var existing))
                                    {
                                        pathfindingCosts = Mathf.Min(pathfindingCosts, existing);
                                    }

                                    pathfindingCostsByLakeNode[lakeNode] = pathfindingCosts;
                                }
                            }
                        }
                    }
                }

                //Using Kruskal's algorithm for calculating a minimum-spanning-tree
                void FilterRivers()
                {
                    var hierarchy = Enumerable.Range(0, Lakes.Count).ToArray();
                    Rivers = Rivers.OrderByDescending(x => x.Length).ToList();

                    for (var i = Rivers.Count - 1; i >= 0; i--)
                    {
                        var river = Rivers[i];
                        var sourceRoot = FindHierarchyRoot(hierarchy, river.SourceLakeIndex);
                        var targetRoot = FindHierarchyRoot(hierarchy, river.TargetLakeIndex);

                        if (sourceRoot == targetRoot)
                        {
                            Rivers.RemoveAt(i);
                            continue;
                        }

                        hierarchy[sourceRoot] = targetRoot;
                    }

                    int FindHierarchyRoot(int[] hierarchy, int nodeIndex)
                    {
                        while (nodeIndex != hierarchy[nodeIndex])
                        {
                            nodeIndex = hierarchy[nodeIndex];
                        }

                        return nodeIndex;
                    }
                }

                // Run A* pathfinding that connects the two lakes, using the the RiverGenerationSettings 
                void ComputeRiverPaths()
                {
                    for (var i = Rivers.Count - 1; i >= 0; i--)
                    {
                        var river = Rivers[i];
                        var nodeLimit = Mathf.Max(GetRiverGenerationSettings(river.SourceNode).PathfindingNodeLimit, GetRiverGenerationSettings(river.TargetNode).PathfindingNodeLimit);

                        pathFinderState.Reset();
                        river.Path = PathFinder<TerrainNode>.ShortestPathToTarget(river.SourceNode,
                                                                                  river.TargetNode,
                                                                                  current => GetHScore(current, river.TargetNode),
                                                                                  current => GetEdges(current, river.TargetNode),
                                                                                  current => ShouldContinue(current, river.TargetNode),
                                                                                  pathFinderState,
                                                                                  nodeLimit,
                                                                                  false);

                        if (river.Path == null)
                        {
                            Rivers.RemoveAt(i);
                            continue;
                        }

                        river.ElevationByNode = new Dictionary<TerrainNode, short>();
                        river.WaterLevelByNode = new Dictionary<TerrainNode, short>();
                    }

                    float GetHScore(TerrainNode current, TerrainNode target)
                    {
                        return current.Coordinates.DistanceTo(target.Coordinates);
                    }

                    IEnumerable<PathFinder<TerrainNode>.Edge> GetEdges(TerrainNode current, TerrainNode target)
                    {
                        foreach (var hexCoordinates in current.Coordinates.ImmediateNeighbors)
                        {
                            var neighborIndex = graph.GetIndex(hexCoordinates);
                            if (neighborIndex == -1)
                            {
                                continue;
                            }

                            var neighbor = graph.Get(neighborIndex);
                            if (hexCoordinates != target.Coordinates && neighbor.Type != TerrainNode.NodeType.Land)
                            {
                                continue;
                            }

                            var riverGenerationSettings = GetRiverGenerationSettings(neighbor);
                            if (riverGenerationSettings == null)
                            {
                                continue;
                            }

                            var elevationDifference = neighbor.Elevation - current.Elevation;
                            var pathfindingCosts = Mathf.Max(1f, riverGenerationSettings.GetPathFindingCosts(elevationDifference));

                            yield return new PathFinder<TerrainNode>.Edge()
                            {
                                Distance = pathfindingCosts,
                                Value = neighbor
                            };
                        }
                    }

                    bool ShouldContinue(TerrainNode current, TerrainNode target)
                    {
                        return current != target;
                    }
                }

                // Walk the path and apply the correct elevation and water-level using the RiverGenerationSettings 
                void ApplyRiverSegments()
                {
                    foreach (var river in Rivers)
                    {
                        ComputeElevationAndWaterLevel();
                        ApplyElevationAndWaterLevel();
                        SetSurroundingWaterLevel();
                        RaiseLakeBorders();

                        // Determine the elevation and water-level by finding the surface elevation and sampling the elevation curve in the RiverGenerationSettings
                        void ComputeElevationAndWaterLevel()
                        {
                            for (var i = 1; i < river.Path.Count - 1; i++)
                            {
                                var pathNode = river.Path[i];
                                var riverGenerationSettings = GetRiverGenerationSettings(pathNode);
                                var radius = riverGenerationSettings.Radius;
                                var pathT = i / (float)(river.Path.Count - 2);
                                var linearElevation = Mathf.Lerp(river.SourceNode.Elevation, river.TargetNode.Elevation, pathT);
                                var linearWaterLevel = Mathf.Lerp(river.SourceNode.WaterLevel, river.TargetNode.WaterLevel, pathT);
                                var surfaceElevation = float.MaxValue;

                                // Nodes around river affect surface elevation
                                foreach (var hexCoordinates in HexCoordinates.Ring(pathNode.Coordinates, radius + 1))
                                {
                                    var nodeIndex = graph.GetIndex(hexCoordinates);
                                    if (nodeIndex == -1)
                                    {
                                        continue;
                                    }

                                    var node = graph.Get(nodeIndex);
                                    if (node.Type != TerrainNode.NodeType.Land)
                                    {
                                        continue;
                                    }

                                    surfaceElevation = Mathf.Min(surfaceElevation, node.Elevation);
                                }

                                // Compute water level and elevation for all river nodes
                                for (var j = radius; j >= 0; j--)
                                {
                                    var curveT = 1f - j / (float)radius;
                                    var depthFromCurve = riverGenerationSettings.DepthCurve.Evaluate(curveT);

                                    foreach (var hexCoordinates in HexCoordinates.Ring(pathNode.Coordinates, j))
                                    {
                                        var nodeIndex = graph.GetIndex(hexCoordinates);
                                        if (nodeIndex == -1)
                                        {
                                            continue;
                                        }

                                        var node = graph.Get(nodeIndex);
                                        if (node.Type != TerrainNode.NodeType.Land)
                                        {
                                            continue;
                                        }

                                        AddOrUpdateElevation(node, linearElevation, surfaceElevation, depthFromCurve, riverGenerationSettings.Erosion);
                                        AddOrUpdateWaterLevel(node, linearWaterLevel, surfaceElevation, riverGenerationSettings.Erosion);
                                    }
                                }
                            }

                            void AddOrUpdateElevation(TerrainNode node, float linearElevation, float surfaceElevation, float depthFromCurve, float erosion)
                            {
                                var elevationF = Mathf.Lerp(surfaceElevation, linearElevation, erosion);
                                elevationF = Mathf.Min(elevationF, surfaceElevation);
                                elevationF += depthFromCurve;
                                elevationF = Mathf.Round(elevationF);
                                var elevation = (short)elevationF;

                                if (river.ElevationByNode.TryGetValue(node, out var existingElevation))
                                {
                                    river.ElevationByNode[node] = elevation < existingElevation ? elevation : existingElevation;
                                    return;
                                }

                                river.ElevationByNode.Add(node, elevation);
                            }

                            void AddOrUpdateWaterLevel(TerrainNode node, float linearWaterLevel, float surfaceElevation, float erosion)
                            {
                                var waterLevelF = Mathf.Lerp(surfaceElevation, linearWaterLevel, erosion);
                                waterLevelF = Mathf.Min(waterLevelF, surfaceElevation);
                                waterLevelF = Mathf.Round(waterLevelF);
                                var waterLevel = (short)waterLevelF;

                                if (river.WaterLevelByNode.TryGetValue(node, out var existingWaterLevel))
                                {
                                    river.WaterLevelByNode[node] = waterLevel > existingWaterLevel ? waterLevel : existingWaterLevel;
                                    return;
                                }

                                river.WaterLevelByNode.Add(node, waterLevel);
                            }
                        }

                        void ApplyElevationAndWaterLevel()
                        {
                            foreach (var (node, elevation) in river.ElevationByNode)
                            {
                                node.Elevation = elevation;
                                node.WaterLevel = river.WaterLevelByNode[node];
                                node.Type = TerrainNode.NodeType.River;
                            }
                        }

                        //Water shader requires the WaterLevel of neighbors to be equal or a seam will be visible (an artifact due to how water shader renders columns of water)
                        void SetSurroundingWaterLevel()
                        {
                            for (var i = 1; i < river.Path.Count - 1; i++)
                            {
                                var pathNode = river.Path[i];
                                var waterLevel = pathNode.WaterLevel;
                                var radius = GetRiverGenerationSettings(pathNode).Radius;
                                foreach (var hexCoordinates in HexCoordinates.Ring(pathNode.Coordinates, radius + 1))
                                {
                                    var nodeIndex = graph.GetIndex(hexCoordinates);
                                    if (nodeIndex == -1)
                                    {
                                        continue;
                                    }

                                    var node = graph.Get(nodeIndex);

                                    //Skip nodes that are part of the path or already have their water-level set
                                    if (node.Type != TerrainNode.NodeType.Land || node.WaterLevel != 0)
                                    {
                                        continue;
                                    }

                                    node.WaterLevel = (short)Mathf.Min(node.Elevation, waterLevel);
                                }
                            }
                        }

                        // Raise the elevation of all river nodes that are next to a lake to one below water-level, creating a waterfall
                        void RaiseLakeBorders()
                        {
                            foreach (var lake in Lakes)
                            {
                                foreach (var lakeBorderNode in lake.BorderNodes)
                                {
                                    foreach (var hexCoordinates in lakeBorderNode.Coordinates.ImmediateNeighbors)
                                    {
                                        var neighborIndex = graph.GetIndex(hexCoordinates);
                                        if (neighborIndex == -1)
                                        {
                                            continue;
                                        }

                                        var neighbor = graph.Get(neighborIndex);
                                        if (neighbor.Type == TerrainNode.NodeType.River && neighbor.WaterLevel > lakeBorderNode.WaterLevel)
                                        {
                                            neighbor.Elevation = (short)(neighbor.WaterLevel - 1);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            RiverGenerationSettings GetRiverGenerationSettings(TerrainNode terrainNode)
            {
                if (riverGenerationSettingsCache.TryGetValue(terrainNode, out var riverGenerationSettings))
                {
                    return riverGenerationSettings;
                }

                riverGenerationSettings = biomesMap.GetBiome((int)terrainNode.Biomes).RiverGenerationSettings;
                riverGenerationSettingsCache.Add(terrainNode, riverGenerationSettings);

                return riverGenerationSettings;
            }
        }

        public static void ComputeBiomeDensityAndEncodeBiomes(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
            var biomesMap = worldDefinition.BiomesMap;
            var biomeMultiplierByBiomeIndex = new List<KeyValuePair<int, float>>();

            for (var i = 0; i < graph.Count; i++)
            {
                biomeMultiplierByBiomeIndex.Clear();
                var node = graph.Get(i);

                for (var j = 0; j < node.BiomesMultipliers.Length; j++)
                {
                    var biomeMultiplier = node.BiomesMultipliers[j];
                    if (biomeMultiplier <= 0f)
                    {
                        continue;
                    }

                    var biome = biomesMap.GetBiome(j);
                    if (biome == null)
                    {
                        continue;
                    }

                    biomeMultiplierByBiomeIndex.Add(new KeyValuePair<int, float>(j, biomeMultiplier));
                }

                biomeMultiplierByBiomeIndex.Sort((a, b) => b.Value.CompareTo(a.Value));
                node.BiomeDensity = 0;
                node.Biomes = 0;

                var count = Mathf.Min(biomeMultiplierByBiomeIndex.Count, 4);
                for (var j = 0; j < count; j++)
                {
                    var kvp = biomeMultiplierByBiomeIndex[j];

                    node.BiomeDensity += (uint)(kvp.Value * 128) << j * 8;
                    node.Biomes += (uint)kvp.Key << j * 8;
                }
            }
        }

        public static void ComputeTerrainDistances(WorldDefinition worldDefinition, HexGraph<TerrainNode> graph)
        {
#if UNITY_EDITOR
                EditorUtility.DisplayProgressBar(
                    "World Generation",
                    "Compute Terrain Distances",
                    0.0f);
#endif
            DistanceToSea();
            DistanceToWater();
            DistancesToBiomes();

            void DistanceToSea()
            {
                graph.DistanceTo(node => node.Type == TerrainNode.NodeType.Sea,
                                 node => node.DistanceToSea, (node, value) =>
                                 {
                                     node.DistanceToSea = value;
                                 });

                var max = int.MinValue;
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    if (node.DistanceToSea > max)
                    {
                        max = node.DistanceToSea;
                    }
                }

                var iMax = 1f / max;

                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    node.DistanceToSeaRelative = Mathf.Clamp01(node.DistanceToSea * iMax);
                }
            }

            void DistanceToWater()
            {
                graph.DistanceTo(node => node.Water,
                                 node => node.DistanceToWater, (node, value) =>
                                 {
                                     node.DistanceToWater = value;
                                 });

                var max = int.MinValue;
                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    if (node.DistanceToWater > max)
                    {
                        max = node.DistanceToWater;
                    }
                }

                var iMax = 1f / max;

                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    node.DistanceToWaterRelative = Mathf.Clamp01(node.DistanceToWater * iMax);
                }
            }

            void DistancesToBiomes()
            {
                var biomesMap = worldDefinition.BiomesMap;
                var biomesCount = biomesMap.Count;

                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    node.DistancesToBiomes = new int[biomesCount];
                    node.BiomesMultipliers = new float[biomesCount];
                    node.Biomes = (uint)biomesMap.GetIndexAt(node.WorldPosition);
                }

                for (var i = 0; i < biomesCount; i++)
                {
                    var index = i;
                    graph.DistanceTo(node => node.Biomes == index,
                                     node => node.DistancesToBiomes[index],
                                     (node, value) => node.DistancesToBiomes[index] = value);
                }

                for (int i = 0, n = graph.Count; i < n; i++)
                {
                    var node = graph.Get(i);
                    var min = node.DistanceToSea;
                    for (var j = 0; j < biomesCount; j++)
                    {
                        var biome = biomesMap.GetBiome(j);
                        var distance = node.DistancesToBiomes[j];

                        node.BiomesMultipliers[j] = distance < 0 ? -1 : Mathf.Clamp01(1 - distance / (float)biome.TransitionLength);

                        if (node.Biomes != j && distance >= 0 && distance < min)
                        {
                            min = distance;
                        }
                    }

                    node.DistanceToDifferentBiomes = min;
                }

                for (var i = 0; i < biomesCount; i++)
                {
                    var max = int.MinValue;
                    for (int j = 0, n = graph.Count; j < n; j++)
                    {
                        var node = graph.Get(j);
                        if (node.Biomes != i)
                        {
                            continue;
                        }

                        if (node.DistanceToDifferentBiomes > max)
                        {
                            max = node.DistanceToDifferentBiomes;
                        }
                    }

                    var iMax = 1f / max;

                    for (int j = 0, n = graph.Count; j < n; j++)
                    {
                        var node = graph.Get(j);
                        if (node.Biomes != i)
                        {
                            continue;
                        }

                        node.DistanceToDifferentBiomesRelative = Mathf.Clamp01(node.DistanceToDifferentBiomes * iMax);
                    }
                }
            }
        }



        public static void SetupEntitiesGraph(HexGraph<TerrainNode> terrainGraph, HexGraph<EntityNode> entitiesGraph)
        {
#if UNITY_EDITOR
            EditorUtility.DisplayProgressBar(
                "World Generation",
                "Setup Entities Graph",
                0.0f);
#endif
            for (int i = 0, n = entitiesGraph.Count; i < n; i++)
            {
                var node = entitiesGraph.Get(i);
                var coordinates = node.Coordinates;
                var (terrainCoordinates0, terrainCoordinates1, terrainCoordinates2) = coordinates.TerrainCoordinates();
                var (terrainIndex0, terrainIndex1, terrainIndex2) = (terrainGraph.GetIndex(terrainCoordinates0), terrainGraph.GetIndex(terrainCoordinates1), terrainGraph.GetIndex(terrainCoordinates2));
                var terrainNodes = (terrainGraph.Get(terrainIndex0), terrainGraph.Get(terrainIndex1), terrainGraph.Get(terrainIndex2));
                node.Setup(terrainNodes);
            }

#if UNITY_EDITOR
            EditorUtility.ClearProgressBar();
#endif
        }

        public class BuildingGen
        {
            public WorldDefinition WorldDefinition;
            public int BuildingIndex;
            public BuildingBiome BuildingBiomeDef;
            public int WorldBiomeIndex;
            public List<int> Indices = new List<int>();
            public int Count;
            public bool[] ValidGrid;
            public List<int> ValidOrigins;
            public CommonRNG Random;
            public Dictionary<string, double> GenTimers = new Dictionary<string, double>();
            public Dictionary<string, DateTime> StartTimes = new Dictionary<string, DateTime>();
            public bool Done;

            public void StartStep(string genStep)
            {
                StartTimes[genStep] = DateTime.UtcNow;
            }

            public void EndStep(string genStep)
            {
                double duration = DateTime.UtcNow.Subtract(StartTimes[genStep]).TotalSeconds;
                if (!GenTimers.ContainsKey(genStep))
                {
                    GenTimers.Add(genStep, duration);
                }
                else
                {
                    GenTimers[genStep] += duration;
                }
            }

            public BuildingGen(WorldDefinition worldDefinition, int buildingIndex, BuildingBiome buildingBiomeDef, int worldBiomeIndex,
                HexGraph<EntityNode> graph, bool[] takenGrid, List<HexCoordinates> buildings)
            {
                WorldDefinition = worldDefinition;
                BuildingIndex = buildingIndex;
                BuildingBiomeDef = buildingBiomeDef;
                WorldBiomeIndex = worldBiomeIndex;

                Random = new CommonRNG(BuildingBiomeDef.PoissonDiscSampling.Seed);

                ValidGrid = new bool[graph.Count];
                ValidOrigins = new List<int>();

                int validCount = 0;

                // build valid grid and valid origins
                for (int k = 0, l = graph.Count; k < l; k++)
                {
                    if (!takenGrid[k])
                    {
                        var node = graph.Get(k);
                        var biomeValue = node.GetBiomeValue(WorldBiomeIndex);
                        var coordinates = node.Coordinates;

                        if (biomeValue > 0)
                        {
                            ValidGrid[k] = true;
                            validCount++;

                            if (biomeValue <= 0 || biomeValue < 1 && !Random.Bool(biomeValue))
                            {
                                continue;
                            }

                            if (buildings.All(c => node.Coordinates.DistanceTo(c) > BuildingBiomeDef.PoissonDiscSampling.MinDistance))
                            {
                                ValidOrigins.Add(k);
                            }
                        }
                    }
                }

                //Debug.Log("Valid grid count: " + validCount);
            }

            public bool GenerateNext(HexGraph<EntityNode> graph, bool[] takenGrid, int debugIndex, List<HexCoordinates> buildings, List<BuildingGen> buildingsToGen)
            {
                StartStep("Placing Building");

                //Debug.Log("GenerateNext " + ValidOrigins.Count);

                int attempts = BuildingBiomeDef.PoissonDiscSampling.Attempts;
                while (attempts > 0 && ValidOrigins.Count > 0)
                {
                    var originIndex = Random.Int(ValidOrigins.Count);

                    var candidate = ValidOrigins[originIndex];
                    if (Occupy(candidate, graph, takenGrid, debugIndex, buildings, buildingsToGen))
                    {
                        //Debug.Log("******** Found valid origin"); 
                        Count++;
                        return true;
                    }
                    else
                    {
                        ValidOrigins.RemoveAt(originIndex);
                    }

                    attempts--;
                }

                EndStep("Placing Building");

                return false;
            }

            bool Occupy(int centerIndex, HexGraph<EntityNode> graph, bool[] takenGrid, int debugIndex, List<HexCoordinates> buildings, List<BuildingGen> buildingsToGen)
            {
                var details = WorldDefinition.BuildingsMap.GetBuilding(BuildingIndex).BuildingDetails;

                if (!ValidGrid[centerIndex])
                {
                    return false;
                }

                var node = graph.Get(centerIndex);

                // DAB NOTE: This should not be necesary because we remove these when the building is placed. Keeping this here until we figure out why the other way isnt working.
                if (buildings.Any(c => node.Coordinates.DistanceTo(c) <= BuildingBiomeDef.PoissonDiscSampling.MinDistance))
                {
                    return false;
                }

                StartStep("Finding Direction");

                var randI = Random.Int(HexDirectionExtensions.Flat.Length);
                var facingDirection = HexDirectionExtensions.Flat[randI];

                var valid = false;
                for (int i = 0, n = HexDirectionExtensions.Flat.Length; i < n; i++)
                {
                    if (IsValid(centerIndex, details.Footprint, facingDirection, graph))
                    {
                        valid = true;
                        break;
                    }

                    facingDirection = facingDirection.NextFlat();
                }

                if (!valid)
                {
                    return false;
                }

                EndStep("Finding Direction");
                StartStep("Marking Taken Nodes");

                var coordinates = node.Coordinates;
                buildings.Add(coordinates);

                var ignored = WorldDefinition.BuildingsMap.IsIgnored(centerIndex, BuildingIndex);
                if (!ignored || debugIndex == BuildingIndex)
                {
                    foreach (var delta in details.Footprint)
                    {
                        var takenCoordinates = new HexCoordinates(coordinates.X + delta.X, coordinates.Z + delta.Z, Dimensions.OVERWORLD).RotateAround(coordinates, (int)facingDirection / 2);
                        var takenIndex = graph.GetIndex(takenCoordinates);
                        buildingsToGen.ForEach(item => item.ValidGrid[takenIndex] = false);
                        takenGrid[takenIndex] = true;

                        var takenNode = graph.Get(takenIndex);
                        var isCenter = takenIndex == centerIndex;
                        takenNode.Building = new BuildingData
                        {
                            Details = isCenter ? details : null,
                            Direction = facingDirection,
                            Ignored = ignored
                        };
                    }
                }

                ValidGrid[centerIndex] = false;
                const HexDirection outDirection = HexDirection.Ne; // direction to move out for every ring
                // var takenDistance = Random.Range(BuildingBiomeDef.PoissonDiscSampling.MinDistance, BuildingBiomeDef.PoissonDiscSampling.MinDistance * 2);
                for (int i = 1, n = BuildingBiomeDef.PoissonDiscSampling.MinDistance; i < n; i++)
                {
                    coordinates = coordinates.Neighbor(outDirection);
                    var direction = outDirection.NextFlat().NextFlat();
                    for (var j = 0; j != 6; ++j)
                    {
                        for (var k = 0; k != i; ++k)
                        {
                            coordinates = coordinates.Neighbor(direction);
                            var neighborIndex = graph.GetIndex(coordinates);
                            if (neighborIndex >= 0)
                            {
                                ValidGrid[neighborIndex] = false;
                                takenGrid[neighborIndex] = true;
                            }
                        }

                        direction = direction.NextFlat();
                    }
                }

                EndStep("Marking Taken Nodes");
                StartStep("Updating Valid Origins");

                foreach (var buildingToGen in buildingsToGen)
                {
                    int count = buildingToGen.ValidOrigins.RemoveAll(vo =>
                    {
                        var vo_node = graph.Get(vo);
                        return vo_node.Coordinates.DistanceTo(coordinates) <= buildingToGen.BuildingBiomeDef.PoissonDiscSampling.MinDistance;
                    });

                    //Debug.Log("******* [" + buildingToGen.BuildingIndex + "] - Removing " + count + " origins");
                }

                EndStep("Updating Valid Origins");

                return true;
            }

            bool IsValid(int centerIndex, HexCoordinates[] footprint, HexDirection direction, HexGraph<EntityNode> graph)
            {
                if (centerIndex < 0 || !ValidGrid[centerIndex])
                {
                    return false;
                }

                var centerNode = graph.Get(centerIndex);
                var center = centerNode.Coordinates;

                if (centerNode.IsUnevenTerrain())
                {
                    return false;
                }

                var elevation = centerNode.GetElevation();
                if (elevation < 0)
                {
                    return false;
                }

                for (int i = 0, n = footprint.Length; i < n; i++)
                {
                    var delta = footprint[i];
                    if (delta.X == 0 && delta.Z == 0)
                    {
                        continue;
                    }

                    var coordinates = new HexCoordinates(center.X + delta.X, center.Z + delta.Z, Dimensions.OVERWORLD).RotateAround(center, (int)direction / 2);
                    var index = graph.GetIndex(coordinates);
                    if (index < 0 || !ValidGrid[index])
                    {
                        return false;
                    }

                    var node = graph.Get(index);
                    if (node.IsUnevenTerrain() || node.GetElevation() != elevation)
                    {
                        return false;
                    }

                    // TODO: Better footprint
                }

                return true;
            }
        }

        public void ComputeBuildings(int debugIndex = -1)
        {
            // var startTime = DateTime.UtcNow;

            SetBuildings(WorldDefinition, debugIndex, EntitiesGraph);

            //Debug.Log("ComputeBuildings took " + DateTime.UtcNow.Subtract(startTime).TotalSeconds);
#if UNITY_EDITOR
            EditorUtility.ClearProgressBar();
#endif
        }

        public static List<int2> buildingsGenChecked;

        public static void SetBuildings(WorldDefinition worldDefinition, int debugIndex, HexGraph<EntityNode> graph)
        {
            for (int i = 0, n = graph.Count; i < n; i++)
            {
                var node = graph.Get(i);
                node.Building = null;
            }

            var biomesMap = worldDefinition.BiomesMap;
            var buildingsMap = worldDefinition.BuildingsMap;

            var buildings = new List<HexCoordinates>();

            var takenGrid = new bool[graph.Count];
            for (int j = 0, m = graph.Count; j < m; j++)
            {
                var node = graph.Get(j);
                takenGrid[j] = node.IsUnevenTerrain() || node.IsUnderwater();
            }

            for (var worldBiomeIndex = 0; worldBiomeIndex < biomesMap.Biomes.Length; worldBiomeIndex++)
            {
                // var worldBiomeIndex = 1;
                var worldBiomeDef = biomesMap.GetBiome(worldBiomeIndex);

                // generate list of buildings in this biome
                var buildingsToGen = new List<BuildingGen>();
                for (int i = 0, n = debugIndex < 0 ? buildingsMap.Count : Mathf.Min(buildingsMap.Count, debugIndex + 1); i < n; i++)
                {
                    var building = buildingsMap.GetBuilding(i);
                    var buildingBiomeDef = building.GetBiome(worldBiomeDef);
                    if (buildingBiomeDef != null)
                    {
                        buildingsToGen.Add(new BuildingGen(worldDefinition, i, buildingBiomeDef, worldBiomeIndex, graph, takenGrid, buildings));
                        // Debug.Log("**** Biome: " + worldBiomeDef.name + " Building: " + building.name);
                    }
                }

                // Debug.Log("[MG] Valid origin count for biome " + worldBiomeIndex + ": " +
                //           buildingsToGen.Sum(a => a.ValidOrigins.Count));

                // Debug.Log("[MG] Building gen count for biome " + worldBiomeIndex + ": " + buildingsToGen.Count);

#if UNITY_EDITOR
                    EditorUtility.DisplayProgressBar(
                        "World Generation",
                        "Compute Buildings: " + worldBiomeDef.name,
                        0.0f);
#endif

                while (buildingsToGen.Count > 0)
                {
                    foreach (var buildingToGen in buildingsToGen)
                    {
#if UNITY_EDITOR
                            EditorUtility.DisplayProgressBar(
                                "World Generation",
                                "Compute Buildings: " + worldBiomeDef.name + " Index: " + buildingToGen.BuildingIndex + " (" + buildingToGen.Count + ")",
                                0.0f);
#endif

                        //Debug.Log("****** GenerateNext " + buildingsMap.GetBuilding(buildingToGen.BuildingIndex).name);
                        if ((buildingToGen.BuildingBiomeDef.Max != 0 && buildingToGen.Count > buildingToGen.BuildingBiomeDef.Max) ||
                            !buildingToGen.GenerateNext(graph, takenGrid, debugIndex, buildings, buildingsToGen))
                        {
                            //Debug.Log("******** GenerateNext FAILED" + buildingsMap.GetBuilding(buildingToGen.BuildingIndex).name);
                            var building = buildingsMap.GetBuilding(buildingToGen.BuildingIndex);
                            // Debug.Log("[" + worldBiomeDef.name + ":" + building.name + "] Count: " + buildingToGen.Count);

                            // DAB DEBUG: Uncomment this to see how long each step of ComputeBuildings is taking
                            /*foreach(var genStep in buildingToGen.GenTimers)
                            {
                                Debug.Log("[" + genStep.Key + "] " + genStep.Value);
                            }*/

                            buildingToGen.Done = true;
                        }
                        else
                        {
                            //Debug.Log("******** GenerateNext Success " + buildingsMap.GetBuilding(buildingToGen.BuildingIndex).name);
#if UNITY_EDITOR
                                EditorUtility.DisplayProgressBar(
                                    "World Generation",
                                    "Compute Buildings: " + worldBiomeDef.name + " Index: " + buildingToGen.BuildingIndex + " (" + buildingToGen.Count + ")",
                                    0.0f);
#endif
                        }
                    }

                    buildingsToGen.RemoveAll(item => item.Done);
                }
            }
        }

        public void ComputeResources(int debugIndex = -1)
        {
            ComputeResources(WorldDefinition, EntitiesGraph, debugIndex);
        }

        public static void ComputeResources(WorldDefinition worldDefinition, HexGraph<EntityNode> graph, int debugIndex = -1)
        {
            WorldGenStaticDataCache.GenerateCache();

            // var worldDefinition = WorldDefinition;
            // var graph = EntitiesGraph;
            var resourcesMap = worldDefinition.ResourcesMap;

            debugIndex = Mathf.Min(debugIndex, resourcesMap.Count - 1);
            var debug = debugIndex >= 0;

            HashSet<int> debugIds;
            if (debug)
            {
                debugIds = new HashSet<int>();
                for (var i = 0; i < debugIndex; i++)
                {
                    var res = resourcesMap.GetResource(i);
                    if (res == null)
                    {
                        continue;
                    }

                    var clumpId = res.ResourceDetails.ClumpId;
                    debugIds.Add(clumpId);
                }
            }
            else
            {
                debugIds = null;
            }

            for (int i = 0, n = graph.Count; i < n; i++)
            {
                var node = graph.Get(i);
                if (debug)
                {
                    if (node.Resource == null)
                    {
                        continue;
                    }

                    if (node.Resource != null && !debugIds.Contains(node.Resource.Details.ClumpId))
                    {
                        node.Resource = null;
                    }
                }
                else
                {
                    node.Resource = null;
                }
            }

            // these variables are for placing resources with footprints
            var resources = new List<HexCoordinates>();
            var takenGrid = new bool[graph.Count];
            for (int j = 0, m = graph.Count; j < m; j++)
            {
                var node = graph.Get(j);
                takenGrid[j] = node.Building != null;
            }

            var biomesMap = worldDefinition.BiomesMap;
            var mapRandom = new CommonRNG(resourcesMap.Seed.Value);
            for (int i = 0, n = debug ? debugIndex + 1 : resourcesMap.Count; i < n; i++)
            {
                var mapSeed = mapRandom.Int(int.MinValue, int.MaxValue);
                if (debug && i < debugIndex)
                {
                    continue;
                }

                var resourceDefinition = resourcesMap.GetResource(i);
                var resource = resourceDefinition.ResourceDetails;
                if (resource.ClumpId <= 0)
                {
                    continue;
                }

                for (int j = 0, m = resourceDefinition.Count; j < m; j++)
                {
                    var resourceBiome = resourceDefinition.GetBiome(j);
                    var chance = resourceBiome.Chance;
                    if (chance <= 0)
                    {
                        continue;
                    }

                    var biomeIndex = biomesMap.GetBiomeIndex(resourceBiome.Biome);
                    if (biomeIndex < 0)
                    {
                        continue;
                    }

                    var seed = resourceBiome.Noise.Seed + mapSeed;
                    var random = new CommonRNG(seed);

                    var noiseThreshold = resourceBiome.NoiseThreshold;
                    var footprints = WorldGenStaticDataCache.ResourceClumpFootprints[resource.ClumpId];

                    for (int k = 0, l = graph.Count; k < l; k++)
                    {
                        var node = graph.Get(k);
                        if (node.Building != null || node.Resource != null || !node.IsValidElevation(resource))
                        {
                            continue;
                        }

                        var biomeMultiplier = node.GetBiomeValue(biomeIndex);
                        if (biomeMultiplier <= 0)
                        {
                            continue;
                        }

                        var coords = node.Coordinates.Scale(1 / 3f);
                        var offsetCoords = coords.ToOffsetCoordinates();
                        var noise = resourceBiome.Get(offsetCoords.X, offsetCoords.Z);
                        if (noise < noiseThreshold.x || noise > noiseThreshold.y)
                        {
                            noise = 0;
                        }

                        noise = noise.Map(noiseThreshold.x, noiseThreshold.y, 0, 1);
                        if (noise <= 0)
                        {
                            continue;
                        }

                        var place = random.Bool(noise * chance * biomeMultiplier);
                        if (!place)
                        {
                            continue;
                        }

                        // for larger footprints, pick a random orientation and try placing every resource in the clump
                        // if the orientation fails, rotate until we looped back at the original index.
                        var dir = HexDirectionExtensions.Flat[mapRandom.Int(HexDirectionExtensions.Flat.Length)];
                        bool valid = false;
                        for (int d = 0; d < HexDirectionExtensions.All.Length; d++)
                        {
                            // Attempt placement
                            var centerNode = graph.Get(k);
                            if (IsValidFootprint(centerNode, footprints, dir, biomeIndex, resourceBiome, resource, random))
                            {
                                valid = true;
                                break;
                            }

                            // If failed, rotate and try again (unless it's a single footprint centered footprint)
                            if (footprints.Length == 0 || (footprints.Length == 1 && footprints[0].X == 0 && footprints[0].Z == 0))
                            {
                                break;
                            }

                            dir = dir.Next();
                        }

                        if (valid)
                        {
                            var clump = StaticDataCache<ResourceClump>.Get().First(c => c.id == resource.ClumpId);
                            var centerNode = graph.Get(k);
                            var coordinates = centerNode.Coordinates;
                            for (int ii = 0; ii < clump.placements.Count; ii++)
                            {
                                var p = clump.placements[i];
                                var resourceId = p.resource.id;
                                var offsetX = p.xz.x;
                                var offsetZ = p.xz.z;
                                var resourceDir = p.direction;
                                var resFootprints = WorldGenStaticDataCache.ResourceFootprints[resourceId];
                                if (resFootprints.Length == 0)
                                {
                                    resFootprints = new HexCoordinates[] { new HexCoordinates() }; // 0,0 by default
                                }

                                foreach (var resFootprintDelta in resFootprints)
                                {
                                    var delta = resFootprintDelta + new HexCoordinates(offsetX, offsetZ, Dimensions.OVERWORLD);
                                    var takenCoordinates = new HexCoordinates(coordinates.X + delta.X, coordinates.Z + delta.Z, Dimensions.OVERWORLD).RotateAround(coordinates, (int)dir / 2);
                                    var takenIndex = graph.GetIndex(takenCoordinates);
                                    takenGrid[takenIndex] = true;

                                    var takenNode = graph.Get(takenIndex);
                                    var isCenter = resFootprintDelta.X == 0 && resFootprintDelta.Z == 0;
                                    var hexDirection = dir;
                                    if (resourceDir == -1)
                                    {
                                        hexDirection = HexDirectionExtensions.Flat[mapRandom.Int(HexDirectionExtensions.Flat.Length)];
                                    }
                                    else
                                    {
                                        hexDirection = hexDirection.Next(resourceDir);
                                    }

                                    takenNode.Resource = new ResourceData
                                    {
                                        Details = isCenter ? resource : null,
                                        HasDirection = true,
                                        Direction = hexDirection,
                                        ResourceId = resourceId,
                                    };

                                    if (isCenter)
                                    {
                                        resources.Add(takenCoordinates);
                                    }
                                }
                            }
                        }
                    }
                }
            }

            bool IsValidFootprint(EntityNode centerNode, HexCoordinates[] footprint, HexDirection direction, int biomeIndex, ResourceBiome resourceBiome, ResourceDetails resource, CommonRNG random)
            {
                var center = centerNode.Coordinates;
                var elevation = centerNode.GetElevation();

                for (int i = 0, n = footprint.Length; i < n; i++)
                {
                    var delta = footprint[i];
                    if (delta.X == 0 && delta.Z == 0)
                    {
                        continue;
                    }

                    var coordinates = new HexCoordinates(center.X + delta.X, center.Z + delta.Z, Dimensions.OVERWORLD).RotateAround(center, (int)direction / 2);
                    var index = graph.GetIndex(coordinates);
                    if (index < 0)
                    {
                        return false;
                    }

                    var node = graph.Get(index);
                    if (resource.MaxElevationDelta == 0 && node.GetElevation() != elevation)
                    {
                        return false;
                    }

                    if (node.Building != null || node.Resource != null)
                    {
                        return false;
                    }

                    // TODO: Better footprint
                }

                return true;
            }
        }

        public Vector3[][] GetRiverPreviewPoints()
        {
            var riverPoints = new Vector3[Rivers.Count][];

            for (var i = 0; i < Rivers.Count; i++)
            {
                riverPoints[i] = Rivers[i].Path.Select(x => x.Coordinates.ToCenterPosition(true)).ToArray();
            }

            return riverPoints;
        }

        public class TerrainNode : IHexNode, IEquatable<TerrainNode>
        {
            public enum NodeType
            {
                Sea,
                Lake,
                Land,
                River
            }

            public Vector2 WorldPosition => Coordinates.ToCenterPosition(true).sXZ();

            public NodeType Type { get; set; } = NodeType.Sea;

            public int DistanceToSea { get; set; }
            public float DistanceToSeaRelative { get; set; }

            public int DistanceToWater { get; set; }
            public float DistanceToWaterRelative { get; set; }

            public uint Biomes { get; set; }

            public int[] DistancesToBiomes { get; set; }
            public float[] BiomesMultipliers { get; set; }

            public int DistanceToDifferentBiomes { get; set; }
            public float DistanceToDifferentBiomesRelative { get; set; }

            public short Elevation { get; set; }
            public short WaterLevel { get; set; }
            public uint BiomeDensity { get; set; }
            public short LakeDepth { get; set; }
            public bool Water => Type == NodeType.Sea || Type == NodeType.Lake || Type == NodeType.River;


            public bool Equals(TerrainNode other)
            {
                return other != null && Coordinates.Equals(other.Coordinates);
            }
        }

        public class EntityNode : IHexNode
        {
            public Vector3 WorldPosition => Coordinates.ToCenterPosition(false, GetElevation());

            public BuildingData Building { get; set; }
            public ResourceData Resource { get; set; }

            private (TerrainNode, TerrainNode, TerrainNode)? _terrainNodes;

            public (TerrainNode, TerrainNode, TerrainNode) TerrainNodes => _terrainNodes.HasValue
                ? _terrainNodes.Value
                : new ValueTuple<TerrainNode, TerrainNode, TerrainNode>(null, null, null);

            public HexCoordinates TerrainCoordinates => TerrainNodes.Item1.Coordinates;

            public void Setup((TerrainNode, TerrainNode, TerrainNode) terrainNodes)
            {
                if (_terrainNodes.HasValue)
                {
                    return;
                }

                _terrainNodes = terrainNodes;
            }

            public bool IsUnevenTerrain()
            {
                var (e0, e1, e2) = (TerrainNodes.Item1?.Elevation ?? -1, TerrainNodes.Item2?.Elevation ?? -1, TerrainNodes.Item3?.Elevation ?? -1);
                return (e0 != e1 || e1 != e2);
            }

            public short GetElevation()
            {
                var e0 = TerrainNodes.Item1?.Elevation ?? -1;

                return e0;
            }

            public float GetBiomeValue(int biomeIndex)
            {
                if (biomeIndex < 0)
                {
                    return 0;
                }

                var terrainNode = TerrainNodes.Item1;
                if (terrainNode == null)
                {
                    return 0;
                }

                var biomeMultiplier = terrainNode.BiomesMultipliers[biomeIndex];
                if (biomeMultiplier <= 0)
                {
                    return 0;
                }

                var totalBiomesMultipliers = 0f;
                for (int i = 0, n = terrainNode.BiomesMultipliers.Length; i < n; i++)
                {
                    var mult = terrainNode.BiomesMultipliers[i];
                    if (mult < 0)
                    {
                        continue;
                    }

                    totalBiomesMultipliers += mult;
                }

                biomeMultiplier /= totalBiomesMultipliers;

                return biomeMultiplier;
            }

            public bool IsUnderwater() => (TerrainNodes.Item1?.Water ?? true) || (TerrainNodes.Item2?.Water ?? true) || (TerrainNodes.Item3?.Water ?? true);

            public short WaterLevel()
            {
                return System.Math.Min((TerrainNodes.Item1?.WaterLevel ?? short.MaxValue),
                                       System.Math.Min((TerrainNodes.Item2?.WaterLevel ?? short.MaxValue), (TerrainNodes.Item3?.WaterLevel ?? short.MaxValue)));
            }

            public short WaterDepth()
            {
                return (short)(WaterLevel() - GetElevation());
            }

            public bool IsValidElevation(ResourceDetails resource)
            {
                if (resource.MaxElevationDelta == 0 && IsUnevenTerrain())
                {
                    return false;
                }

                bool isUnderwater = IsUnderwater();
                if (resource.SpawnsInWater && isUnderwater)
                {
                    short depth = WaterDepth();
                    if (depth >= resource.WaterDepthRange.x && depth <= resource.WaterDepthRange.y)
                    {
                        return true;
                    }
                }

                if (resource.SpawnsOnLand && !isUnderwater)
                {
                    short elevation = GetElevation();
                    short waterLevel = WaterLevel();
                    if (elevation - waterLevel >= resource.LandElevationRange.x && elevation - waterLevel <= resource.LandElevationRange.y)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public class BuildingData
        {
            public BuildingDetails Details { get; set; }
            public HexDirection Direction { get; set; }
            public bool Ignored { get; set; }
        }

        public class ResourceData
        {
            public ResourceDetails Details { get; set; }
            public int ResourceId { get; set; }
            public HexDirection Direction { get; set; }
            public bool HasDirection { get; set; }
        }

        public class Lake
        {
            public List<TerrainNode> BorderNodes { get; set; }
            public int MinCircumference { get; set; }
            public int NodeId { get; set; }
            public int Id { get; set; }
        }

        public class River
        {
            public int SourceLakeIndex { get; set; }
            public int TargetLakeIndex { get; set; }
            public TerrainNode SourceNode { get; set; }
            public TerrainNode TargetNode { get; set; }
            public int Length { get; set; }
            public List<TerrainNode> Path { get; set; }
            public Dictionary<TerrainNode, short> ElevationByNode { get; set; }
            public Dictionary<TerrainNode, short> WaterLevelByNode { get; set; }

            public int SourceLakeId { get; set; }
            public int Id;
            public int LocalId;
        }


    }
}