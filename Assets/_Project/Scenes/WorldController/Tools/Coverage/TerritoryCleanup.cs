using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Service for cleaning up and post-processing empire territories.
    /// Handles removal of thin paths, enclaves, and small territories.
    /// </summary>
    public class TerritoryCleanup
    {
        private readonly TerrainQueryService _terrain;
        private readonly CoverageSettings _settings;
        private HashSet<Vector2Int> _landChunks;

        public TerritoryCleanup(TerrainQueryService terrain, CoverageSettings settings)
        {
            _terrain = terrain;
            _settings = settings;
        }

        public void SetLandChunks(HashSet<Vector2Int> landChunks)
        {
            _landChunks = landChunks;
        }

        /// <summary>
        /// Remove thin paths/tendrils from empire territories.
        /// Chunks with only 1 same-empire neighbor are likely part of thin paths and get reassigned.
        /// Also detects "lane" patterns where chunks form a line (exactly 2 colinear neighbors).
        /// Repeats until no more thin chunks are found.
        /// </summary>
        public void RemoveThinPaths(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            const int minSameEmpireNeighbors = 2; // Require at least 2 neighbors from same empire
            int totalReassigned = 0;
            int iterations = 0;
            const int maxIterations = 50; // Safety limit

            // Track chunks that have already been reassigned to prevent oscillation
            // Once a chunk is moved, it won't be moved again in this cleanup pass
            var alreadyReassigned = new HashSet<Vector2Int>();

            // Use the persistent ChunkToEmpire mapping directly instead of rebuilding each iteration.
            // We keep it in sync by updating it on every reassignment below.
            var chunkToEmpire = empireTree.ChunkToEmpire;

            var nbuf = new Vector2Int[4]; // Reusable buffer for zero-alloc neighbor lookups

            bool changed = true;
            while (changed && iterations < maxIterations)
            {
                changed = false;
                iterations++;

                // Find thin chunks (only 1 same-empire neighbor OR lane pattern)
                // Skip chunks that have already been reassigned in this cleanup pass
                var thinChunks = new List<(Vector2Int chunk, EmpireExpansionTree.Node empire)>();

                foreach (var kvp in chunkToEmpire)
                {
                    var chunk = kvp.Key;
                    var empire = kvp.Value;

                    if (alreadyReassigned.Contains(chunk)) continue;

                    // Count same-empire neighbors and track their positions
                    var sameEmpireNeighborPositions = new List<Vector2Int>();
                    TerrainQueryService.GetNeighbors4(chunk, nbuf);
                    for (int d = 0; d < 4; d++)
                    {
                        if (chunkToEmpire.TryGetValue(nbuf[d], out var neighborEmpire) &&
                            neighborEmpire == empire)
                        {
                            sameEmpireNeighborPositions.Add(nbuf[d]);
                        }
                    }

                    var sameEmpireNeighbors = sameEmpireNeighborPositions.Count;

                    // If too few same-empire neighbors, mark as thin
                    if (sameEmpireNeighbors < minSameEmpireNeighbors)
                    {
                        thinChunks.Add((chunk, empire));
                    }
                    // Detect lane pattern: exactly 2 neighbors that are on opposite sides (colinear)
                    else if (sameEmpireNeighbors == 2 && IsLanePattern(chunk, sameEmpireNeighborPositions))
                    {
                        thinChunks.Add((chunk, empire));
                    }
                }

                // Reassign thin chunks to the best neighboring empire
                foreach (var (chunk, currentEmpire) in thinChunks)
                {
                    var bestEmpire = FindBestReassignmentTarget(chunk, currentEmpire, empireTree);
                    if (bestEmpire != null)
                    {
                        // Reassign chunk (update both OwnedChunks and ChunkToEmpire)
                        currentEmpire.OwnedChunks.Remove(chunk);
                        bestEmpire.OwnedChunks.Add(chunk);
                        chunkToEmpire[chunk] = bestEmpire;
                        alreadyReassigned.Add(chunk);
                        changed = true;
                        totalReassigned++;

                        // Record chunk reassignment for animation
                        history?.RecordChunkClaim(chunk, bestEmpire.Id);
                    }
                    else
                    {
                        // Truly no empire exists - remove (shouldn't happen)
                        currentEmpire.OwnedChunks.Remove(chunk);
                        chunkToEmpire.Remove(chunk);
                        alreadyReassigned.Add(chunk);
                        changed = true;
                        totalReassigned++;
                        Debug.LogWarning($"[TerritoryCleanup] Thin chunk {chunk} has no empire to assign to - removed");
                    }
                }
            }

            if (totalReassigned > 0)
            {
                Debug.Log($"[TerritoryCleanup] Removed {totalReassigned} thin path chunks in {iterations} iterations");
            }
        }

        /// <summary>
        /// Check if a chunk's neighbors form a "lane" pattern - exactly 2 neighbors on opposite sides.
        /// This detects linear chains of chunks that should be cleaned up.
        /// </summary>
        private static bool IsLanePattern(Vector2Int chunk, List<Vector2Int> neighbors)
        {
            if (neighbors.Count != 2) return false;

            // Calculate direction vectors from chunk to each neighbor
            var dir1 = neighbors[0] - chunk;
            var dir2 = neighbors[1] - chunk;

            // If neighbors are on opposite sides, their direction vectors will sum to (0,0)
            // This means they are colinear through the center chunk
            return (dir1 + dir2) == Vector2Int.zero;
        }

        /// <summary>
        /// Remove enclaves - disconnected groups of chunks that are isolated from the main empire body.
        /// Keeps only the largest connected component per empire, reassigns others to neighbors.
        /// </summary>
        public void RemoveEnclaves(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            int totalReassigned = 0;

            // Use persistent ChunkToEmpire mapping directly (kept in sync by callers)
            var chunkToEmpire = empireTree.ChunkToEmpire;

            foreach (var empire in empireTree.AllNodes.ToList())
            {
                if (empire.OwnedChunks.Count == 0) continue;

                // Find all connected components for this empire
                var components = FindConnectedComponents(empire.OwnedChunks);

                if (components.Count <= 1) continue; // No enclaves - empire is fully connected

                // Keep only the largest component
                var largest = components.OrderByDescending(c => c.Count).First();

                foreach (var component in components)
                {
                    if (component == largest) continue;

                    // Reassign each chunk in smaller components to neighboring empires
                    foreach (var chunk in component)
                    {
                        var bestEmpire = FindBestReassignmentTarget(chunk, empire, empireTree);
                        if (bestEmpire != null)
                        {
                            empire.OwnedChunks.Remove(chunk);
                            bestEmpire.OwnedChunks.Add(chunk);
                            chunkToEmpire[chunk] = bestEmpire;
                            totalReassigned++;

                            // Record in history
                            history?.RecordEnclaveRemoved(chunk, bestEmpire.Id, empire.Id);
                        }
                        else
                        {
                            // Truly no empire exists - remove (shouldn't happen)
                            empire.OwnedChunks.Remove(chunk);
                            chunkToEmpire.Remove(chunk);
                            totalReassigned++;
                            Debug.LogWarning($"[TerritoryCleanup] Chunk {chunk} has no empire to assign to - removed");
                        }
                    }
                }
            }

            if (totalReassigned > 0)
            {
                Debug.Log($"[TerritoryCleanup] Removed {totalReassigned} enclave chunks");
            }
        }

        /// <summary>
        /// Find all connected components in a set of chunks using flood-fill.
        /// Returns a list of sets, each containing the chunks in one connected component.
        /// </summary>
        public List<HashSet<Vector2Int>> FindConnectedComponents(ICollection<Vector2Int> chunks)
        {
            var components = new List<HashSet<Vector2Int>>();
            var visited = new HashSet<Vector2Int>();
            var chunkSet = new HashSet<Vector2Int>(chunks);

            foreach (var startChunk in chunks)
            {
                if (visited.Contains(startChunk)) continue;

                // Flood-fill to find connected component
                var component = new HashSet<Vector2Int>();
                var queue = new Queue<Vector2Int>();
                queue.Enqueue(startChunk);
                visited.Add(startChunk);

                while (queue.Count > 0)
                {
                    var current = queue.Dequeue();
                    component.Add(current);

                    // Check all neighbors
                    foreach (var neighbor in TerrainQueryService.GetNeighborChunks(current))
                    {
                        if (chunkSet.Contains(neighbor) && !visited.Contains(neighbor))
                        {
                            visited.Add(neighbor);
                            queue.Enqueue(neighbor);
                        }
                    }
                }

                components.Add(component);
            }

            return components;
        }

        /// <summary>
        /// Dissolve territories that are too small (below MinTerritorySize).
        /// Distributes their chunks to neighboring empires.
        /// </summary>
        public void DissolveSmallTerritories(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            if (_landChunks == null || _settings == null) return;

            var smallEmpires = empireTree.AllNodes
                .Where(e =>
                {
                    var landChunks = e.OwnedChunks.Count(c => _landChunks.Contains(c));
                    return landChunks < _settings.MinTerritorySize && landChunks > 0;
                })
                .ToList();

            if (smallEmpires.Count == 0) return;

            Debug.Log($"[TerritoryCleanup] Dissolving {smallEmpires.Count} territories below minimum size ({_settings.MinTerritorySize} chunks)");

            foreach (var empire in smallEmpires)
            {
                DissolveEmpireToNeighbors(empireTree, empire, history);
            }

            // Rebuild mappings after dissolution
            empireTree.RebuildChunkMapping();
            SyncOwnedChunksWithMapping(empireTree);
        }

        /// <summary>
        /// Dissolve territories that are too elongated (failing bounding dimension or aspect ratio checks).
        /// </summary>
        public void DissolveElongatedTerritories(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            if (_landChunks == null || _settings == null) return;

            // Skip if both checks are disabled
            if (_settings.MinBoundingDimension <= 0 && _settings.MaxAspectRatio <= 0) return;

            var elongatedEmpires = empireTree.AllNodes
                .Where(e =>
                {
                    var landChunks = e.OwnedChunks.Where(c => _landChunks.Contains(c)).ToList();
                    if (landChunks.Count == 0) return false;

                    // Calculate bounding box
                    var minX = landChunks.Min(c => c.x);
                    var maxX = landChunks.Max(c => c.x);
                    var minY = landChunks.Min(c => c.y);
                    var maxY = landChunks.Max(c => c.y);

                    var width = maxX - minX + 1;
                    var height = maxY - minY + 1;

                    // Check minimum dimension (both width AND height must meet threshold)
                    if (_settings.MinBoundingDimension > 0)
                    {
                        if (width < _settings.MinBoundingDimension || height < _settings.MinBoundingDimension)
                        {
                            return true; // Too thin in one dimension
                        }
                    }

                    // Check aspect ratio
                    if (_settings.MaxAspectRatio > 0)
                    {
                        var aspectRatio = Mathf.Max((float)width / height, (float)height / width);
                        if (aspectRatio > _settings.MaxAspectRatio)
                        {
                            return true; // Too elongated
                        }
                    }

                    return false;
                })
                .ToList();

            if (elongatedEmpires.Count == 0) return;

            Debug.Log($"[TerritoryCleanup] Dissolving {elongatedEmpires.Count} elongated territories " +
                $"(MinDim={_settings.MinBoundingDimension}, MaxAspect={_settings.MaxAspectRatio})");

            foreach (var empire in elongatedEmpires)
            {
                DissolveEmpireToNeighbors(empireTree, empire, history);
            }

            // Rebuild mappings after dissolution
            empireTree.RebuildChunkMapping();
            SyncOwnedChunksWithMapping(empireTree);
        }

        /// <summary>
        /// Dissolve an empire by distributing its chunks to neighboring empires.
        /// </summary>
        public void DissolveEmpireToNeighbors(EmpireExpansionTree empireTree, EmpireExpansionTree.Node empire,
            ExpansionHistory history = null)
        {
            var chunksToDistribute = empire.OwnedChunks.ToList();

            foreach (var chunk in chunksToDistribute)
            {
                var bestEmpire = FindBestReassignmentTarget(chunk, empire, empireTree);
                if (bestEmpire != null)
                {
                    empire.OwnedChunks.Remove(chunk);
                    bestEmpire.OwnedChunks.Add(chunk);
                    empireTree.ChunkToEmpire[chunk] = bestEmpire;
                    history?.RecordDissolution(chunk, bestEmpire.Id, empire.Id);
                }
                else
                {
                    // Truly no empire exists - remove (shouldn't happen normally)
                    empire.OwnedChunks.Remove(chunk);
                    empireTree.ChunkToEmpire.Remove(chunk);
                    Debug.LogWarning($"[TerritoryCleanup] Dissolved chunk {chunk} has no empire to assign to - removed");
                }
            }

            // Remove empire from tree
            empireTree.AllNodes.Remove(empire);
            empireTree.MotherNodes.Remove(empire);
            if (empire.SpawnedFrom != null)
            {
                empire.SpawnedFrom.SpawnedChildren.Remove(empire);
            }
            empireTree.SpawnPaths.RemoveAll(p => p.FromNode == empire || p.ToNode == empire);
        }

        /// <summary>
        /// Remove empires that have no chunks.
        /// </summary>
        public void CleanupEmptyEmpires(EmpireExpansionTree empireTree, List<Vector3> coveragePoints, List<Vector2Int> coverageChunks)
        {
            var emptyEmpires = empireTree.AllNodes.Where(n => n.OwnedChunks.Count == 0).ToList();

            foreach (var empty in emptyEmpires)
            {
                // Remove from parent's children list
                if (empty.SpawnedFrom != null)
                {
                    empty.SpawnedFrom.SpawnedChildren.Remove(empty);
                }

                // Reparent children to grandparent
                foreach (var child in empty.SpawnedChildren)
                {
                    child.SpawnedFrom = empty.SpawnedFrom;
                    if (empty.SpawnedFrom != null)
                    {
                        empty.SpawnedFrom.SpawnedChildren.Add(child);
                    }
                }

                // Remove from mother nodes
                empireTree.MotherNodes.Remove(empty);

                // Remove spawn paths referencing this empire
                empireTree.SpawnPaths.RemoveAll(p => p.FromNode == empty || p.ToNode == empty);
            }

            // Remove from main list
            empireTree.AllNodes.RemoveAll(n => n.OwnedChunks.Count == 0);

            // Also remove from coverage points
            if (emptyEmpires.Count > 0 && coveragePoints != null && coverageChunks != null)
            {
                var emptyPositions = emptyEmpires.Select(e => e.WorldPosition).ToHashSet();
                for (int i = coveragePoints.Count - 1; i >= 0; i--)
                {
                    if (emptyPositions.Contains(coveragePoints[i]))
                    {
                        coveragePoints.RemoveAt(i);
                        if (i < coverageChunks.Count)
                            coverageChunks.RemoveAt(i);
                    }
                }
            }
        }

        /// <summary>
        /// Synchronize OwnedChunks with ChunkToEmpire mapping.
        /// Removes chunks from OwnedChunks if they don't belong to that empire in ChunkToEmpire.
        /// This ensures consistency after post-processing that may have transferred chunks.
        /// </summary>
        public void SyncOwnedChunksWithMapping(EmpireExpansionTree empireTree)
        {
            foreach (var empire in empireTree.AllNodes)
            {
                // Remove chunks that don't belong to this empire according to ChunkToEmpire
                var chunksToRemove = empire.OwnedChunks
                    .Where(c => !empireTree.ChunkToEmpire.TryGetValue(c, out var owner) || owner != empire)
                    .ToList();

                foreach (var chunk in chunksToRemove)
                {
                    empire.OwnedChunks.Remove(chunk);
                }

                if (chunksToRemove.Count > 0)
                {
                    Debug.Log($"[TerritoryCleanup] Removed {chunksToRemove.Count} stale chunks from empire {empire.Id}");
                }
            }
        }

        /// <summary>
        /// Find the best empire to reassign a chunk to.
        /// First tries adjacent neighbors (picks the empire with the most adjacent chunks).
        /// Falls back to nearest empire by distance if no adjacent neighbor is found.
        /// Returns null if no empire is available.
        /// </summary>
        private static EmpireExpansionTree.Node FindBestReassignmentTarget(
            Vector2Int chunk,
            EmpireExpansionTree.Node currentEmpire,
            EmpireExpansionTree empireTree)
        {
            // Count neighbors by empire (excluding current empire)
            var neighborCounts = new Dictionary<EmpireExpansionTree.Node, int>();
            foreach (var neighbor in TerrainQueryService.GetNeighborChunks(chunk))
            {
                if (empireTree.ChunkToEmpire.TryGetValue(neighbor, out var neighborEmpire) &&
                    neighborEmpire != currentEmpire)
                {
                    neighborCounts.TryGetValue(neighborEmpire, out var count);
                    neighborCounts[neighborEmpire] = count + 1;
                }
            }

            // Find empire with most adjacent chunks (manual loop for efficiency)
            if (neighborCounts.Count > 0)
            {
                EmpireExpansionTree.Node bestEmpire = null;
                int bestCount = 0;
                foreach (var nc in neighborCounts)
                {
                    if (nc.Value > bestCount)
                    {
                        bestCount = nc.Value;
                        bestEmpire = nc.Key;
                    }
                }
                return bestEmpire;
            }

            // Fallback: find nearest empire by distance
            return FindNearestEmpireByDistance(chunk, empireTree, currentEmpire);
        }

        /// <summary>
        /// Find the nearest empire to a chunk by distance.
        /// Used as a fallback when no adjacent empire is found for reassignment.
        /// </summary>
        private static EmpireExpansionTree.Node FindNearestEmpireByDistance(Vector2Int chunk,
            EmpireExpansionTree empireTree, EmpireExpansionTree.Node excludeEmpire = null)
        {
            EmpireExpansionTree.Node nearest = null;
            float nearestDist = float.MaxValue;

            foreach (var empire in empireTree.AllNodes)
            {
                if (empire == excludeEmpire || empire.OwnedChunks.Count == 0)
                    continue;

                foreach (var ownedChunk in empire.OwnedChunks)
                {
                    var dist = Vector2Int.Distance(chunk, ownedChunk);
                    if (dist < nearestDist)
                    {
                        nearestDist = dist;
                        nearest = empire;
                    }
                }
            }

            return nearest;
        }
    }
}