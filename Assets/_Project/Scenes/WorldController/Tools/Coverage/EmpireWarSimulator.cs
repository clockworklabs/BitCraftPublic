using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Represents a contiguous fragment of an empire's territory.
    /// Used for fragment-aware wars where isolated pieces can be conquered separately.
    /// </summary>
    public class TerritoryFragment
    {
        public EmpireExpansionTree.Node ParentEmpire;
        public HashSet<Vector2Int> Chunks;
        public bool IsMainland; // Largest fragment = mainland
        public float LocalStrength;
    }

    /// <summary>
    /// Service for simulating empire wars and territory conquest.
    /// Handles combat strength calculations and territory reassignment.
    /// </summary>
    public class EmpireWarSimulator
    {
        private readonly TerrainQueryService _terrain;
        private readonly TerritoryCleanup _cleanup;
        private readonly CoverageSettings _settings;
        private HashSet<Vector2Int> _landChunks;
        private HashSet<Vector2Int> _chunksWithInlandWaterTiles;

        public EmpireWarSimulator(TerrainQueryService terrain, TerritoryCleanup cleanup, CoverageSettings settings)
        {
            _terrain = terrain;
            _cleanup = cleanup;
            _settings = settings;
        }

        /// <summary>
        /// Update the land chunks reference.
        /// </summary>
        public void SetLandChunks(HashSet<Vector2Int> landChunks)
        {
            _landChunks = landChunks;
        }

        /// <summary>
        /// Update the inland water tiles reference (for inland water border detection).
        /// </summary>
        public void SetChunksWithInlandWaterTiles(HashSet<Vector2Int> chunksWithInlandWaterTiles)
        {
            _chunksWithInlandWaterTiles = chunksWithInlandWaterTiles;
        }

        // ============================================================
        // FRAGMENT WARS
        // ============================================================

        /// <summary>
        /// Run fragment wars - targets isolated territory fragments separated by water.
        /// Fragments are easier to conquer than mainland (50% defense penalty, 1.5x threshold).
        /// This should run BEFORE regular empire wars.
        /// </summary>
        public void RunFragmentWars(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            if (empireTree.AllNodes.Count <= 1) return;

            var allFragments = FindAllFragments(empireTree);
            var conqueredFragments = 0;
            var conqueredChunks = 0;

            foreach (var kvp in allFragments)
            {
                var empire = kvp.Key;
                var fragments = kvp.Value;

                // Skip if only one fragment (no isolated pieces)
                if (fragments.Count <= 1) continue;

                // Check each non-mainland fragment
                foreach (var fragment in fragments.Where(f => !f.IsMainland))
                {
                    if (fragment.Chunks.Count == 0) continue;

                    fragment.LocalStrength = CalculateFragmentDefenseStrength(fragment);

                    // Find adjacent empires to this fragment
                    var adjacentEmpires = GetAdjacentEmpiresToFragment(empireTree, fragment);

                    EmpireExpansionTree.Node bestAttacker = null;
                    float bestRatio = 0f;

                    foreach (var attacker in adjacentEmpires)
                    {
                        // Use attacker's full strength vs fragment's local strength
                        var attackStrength = (float)attacker.OwnedChunks.Count;
                        var ratio = fragment.LocalStrength > 0
                            ? attackStrength / fragment.LocalStrength
                            : float.MaxValue;

                        // Lower threshold for fragments (1.5x instead of 2x)
                        if (ratio > 1.5f && ratio > bestRatio)
                        {
                            bestRatio = ratio;
                            bestAttacker = attacker;
                        }
                    }

                    if (bestAttacker != null)
                    {
                        // Conquer the entire fragment
                        var chunkList = fragment.Chunks.ToList();
                        foreach (var chunk in chunkList)
                        {
                            empire.OwnedChunks.Remove(chunk);
                            bestAttacker.OwnedChunks.Add(chunk);
                            empireTree.ChunkToEmpire[chunk] = bestAttacker;

                            // Record in history
                            history?.RecordWarConquest(chunk, bestAttacker.Id, empire.Id);
                        }

                        conqueredFragments++;
                        conqueredChunks += chunkList.Count;

                        Debug.Log($"[FragmentWars] Empire {bestAttacker.Id} conquered fragment of Empire {empire.Id} " +
                            $"({chunkList.Count} chunks, ratio: {bestRatio:F1})");
                    }
                }
            }

            if (conqueredFragments > 0)
            {
                Debug.Log($"[FragmentWars] {conqueredFragments} fragments conquered ({conqueredChunks} total chunks)");
            }
        }

        // ============================================================
        // THIN TERRITORY WARS
        // ============================================================

        /// <summary>
        /// Run thin territory wars - targets thin snaking paths that are vulnerable to adjacent empires.
        /// A chunk is vulnerable if it has few same-empire neighbors but multiple neighbors from another empire.
        /// This prevents empires from maintaining thin strips that snake between other territories.
        /// </summary>
        public void RunThinTerritoryWars(EmpireExpansionTree empireTree, ExpansionHistory history = null)
        {
            if (empireTree.AllNodes.Count <= 1) return;

            int totalConquered = 0;
            int iterations = 0;
            const int maxIterations = 50; // Safety limit

            // Track chunks already conquered to prevent oscillation
            var alreadyConquered = new HashSet<Vector2Int>();

            // Use persistent ChunkToEmpire mapping directly (already updated by conquests below)
            var chunkToEmpire = empireTree.ChunkToEmpire;

            var neighbors = new Vector2Int[4]; // Reusable buffer for zero-alloc neighbor lookups

            bool changed = true;
            while (changed && iterations < maxIterations)
            {
                changed = false;
                iterations++;

                // Find vulnerable chunks and their potential conquerors
                var conquests = new List<(Vector2Int chunk, EmpireExpansionTree.Node from, EmpireExpansionTree.Node to)>();

                foreach (var kvp in chunkToEmpire)
                {
                    var chunk = kvp.Key;
                    var currentEmpire = kvp.Value;

                    // Skip if already conquered in this pass
                    if (alreadyConquered.Contains(chunk)) continue;

                    // Count neighbors by empire
                    int sameEmpireNeighbors = 0;
                    var enemyNeighborCounts = new Dictionary<EmpireExpansionTree.Node, int>();

                    TerrainQueryService.GetNeighbors4(chunk, neighbors);
                    for (int d = 0; d < 4; d++)
                    {
                        if (chunkToEmpire.TryGetValue(neighbors[d], out var neighborEmpire))
                        {
                            if (neighborEmpire == currentEmpire)
                            {
                                sameEmpireNeighbors++;
                            }
                            else
                            {
                                enemyNeighborCounts.TryGetValue(neighborEmpire, out var count);
                                enemyNeighborCounts[neighborEmpire] = count + 1;
                            }
                        }
                    }

                    // Chunk is vulnerable if:
                    // - Has <= 2 same-empire neighbors (thin path)
                    // - Has an enemy with >= 2 adjacent chunks (contested from that side)
                    if (sameEmpireNeighbors <= 2 && enemyNeighborCounts.Count > 0)
                    {
                        // Find enemy with most neighbors (manual max instead of LINQ OrderByDescending)
                        EmpireExpansionTree.Node bestEnemyNode = null;
                        int bestEnemyCount = 0;
                        foreach (var enc in enemyNeighborCounts)
                        {
                            if (enc.Value > bestEnemyCount)
                            {
                                bestEnemyCount = enc.Value;
                                bestEnemyNode = enc.Key;
                            }
                        }

                        // Enemy wins if:
                        // 1. They have MORE neighbors than current empire, OR
                        // 2. Chunk has only 1 friendly neighbor and enemy has 2+, OR
                        // 3. Chunk has exactly 2 friendly neighbors AND enemy has 2+ (contested snaking border)
                        if (bestEnemyNode != null &&
                            (bestEnemyCount > sameEmpireNeighbors ||
                            (bestEnemyCount >= 2 && sameEmpireNeighbors <= 1) ||
                            (sameEmpireNeighbors == 2 && bestEnemyCount >= 2)))
                        {
                            conquests.Add((chunk, currentEmpire, bestEnemyNode));
                        }
                    }
                }

                // Execute conquests
                foreach (var (chunk, fromEmpire, toEmpire) in conquests)
                {
                    fromEmpire.OwnedChunks.Remove(chunk);
                    toEmpire.OwnedChunks.Add(chunk);
                    empireTree.ChunkToEmpire[chunk] = toEmpire;
                    alreadyConquered.Add(chunk);
                    totalConquered++;
                    changed = true;

                    // Record in history
                    history?.RecordWarConquest(chunk, toEmpire.Id, fromEmpire.Id);
                }
            }

            if (totalConquered > 0)
            {
                Debug.Log($"[ThinTerritoryWars] Conquered {totalConquered} thin-path chunks in {iterations} iterations");
            }
        }

        /// <summary>
        /// Find all territory fragments for each empire.
        /// A fragment is a contiguous group of chunks - empires may have multiple if separated by water.
        /// </summary>
        private Dictionary<EmpireExpansionTree.Node, List<TerritoryFragment>> FindAllFragments(
            EmpireExpansionTree empireTree)
        {
            var result = new Dictionary<EmpireExpansionTree.Node, List<TerritoryFragment>>();

            foreach (var empire in empireTree.AllNodes)
            {
                if (empire.OwnedChunks.Count == 0)
                {
                    result[empire] = new List<TerritoryFragment>();
                    continue;
                }

                var components = _cleanup.FindConnectedComponents(empire.OwnedChunks);
                var fragments = components
                    .Select(chunks => new TerritoryFragment
                    {
                        ParentEmpire = empire,
                        Chunks = chunks,
                        IsMainland = false
                    })
                    .OrderByDescending(f => f.Chunks.Count)
                    .ToList();

                if (fragments.Count > 0)
                    fragments[0].IsMainland = true; // Largest is mainland

                result[empire] = fragments;
            }

            return result;
        }

        /// <summary>
        /// Calculate defense strength for a specific fragment (not whole empire).
        /// Isolated fragments are much weaker than mainland.
        /// </summary>
        private float CalculateFragmentDefenseStrength(TerritoryFragment fragment)
        {
            if (fragment.Chunks.Count == 0) return 0;

            float strength = fragment.Chunks.Count; // Base = fragment size only

            // Apply elevation bonus for this fragment only
            var avgElevation = fragment.Chunks.Average(c => _terrain.GetChunkElevation(c));
            strength += avgElevation * _settings.ElevationDefenseBonus;

            // Coastal bonus for fragment
            var coastalCount = fragment.Chunks.Count(chunk =>
                TerrainQueryService.GetNeighborChunks(chunk).Any(n => _landChunks != null && !_landChunks.Contains(n)));
            var coastalRatio = (float)coastalCount / fragment.Chunks.Count;
            strength *= (1f + coastalRatio * 0.3f); // Reduced coastal bonus for fragments

            // Isolated fragments get NO support from mainland - 50% penalty
            if (!fragment.IsMainland)
            {
                strength *= 0.5f;
            }

            return strength;
        }

        /// <summary>
        /// Get empires adjacent to a specific fragment (not the whole parent empire).
        /// </summary>
        private List<EmpireExpansionTree.Node> GetAdjacentEmpiresToFragment(
            EmpireExpansionTree empireTree, TerritoryFragment fragment)
        {
            var adjacentEmpires = new HashSet<EmpireExpansionTree.Node>();

            foreach (var chunk in fragment.Chunks)
            {
                foreach (var neighbor in TerrainQueryService.GetNeighborChunks(chunk))
                {
                    if (empireTree.ChunkToEmpire.TryGetValue(neighbor, out var neighborEmpire))
                    {
                        // Must be different empire than fragment's parent
                        if (neighborEmpire != fragment.ParentEmpire)
                        {
                            adjacentEmpires.Add(neighborEmpire);
                        }
                    }
                }
            }

            return adjacentEmpires.ToList();
        }

        // ============================================================
        // REGULAR EMPIRE WARS
        // ============================================================

        /// <summary>
        /// Run empire wars post-processing to reassign weak territories.
        /// </summary>
        public void RunWars(EmpireExpansionTree empireTree, List<Vector3> coveragePoints, List<Vector2Int> coverageChunks,
            ExpansionHistory history = null)
        {
            if (empireTree.AllNodes.Count <= 1) return;

            // Calculate effective strength for all empires
            var empireStrengths = new Dictionary<EmpireExpansionTree.Node, float>();
            foreach (var empire in empireTree.AllNodes)
            {
                empireStrengths[empire] = CalculateDefenseStrength(empireTree, empire);
            }

            var avgStrength = empireStrengths.Values.Average();
            var weakThreshold = avgStrength * _settings.WeakTerritoryThreshold;

            // Find weak empires
            var weakEmpires = empireTree.AllNodes
                .Where(n => empireStrengths[n] < weakThreshold &&
                           empireStrengths[n] < _settings.MinEffectiveStrength)
                .OrderBy(n => empireStrengths[n])
                .ToList();

            var conqueredCount = 0;

            foreach (var weakEmpire in weakEmpires)
            {
                if (weakEmpire.OwnedChunks.Count == 0) continue;

                var adjacentEmpires = empireTree.GetAdjacentEmpires(weakEmpire);

                // Find attacker with best attack/defense ratio
                EmpireExpansionTree.Node bestAttacker = null;
                float bestRatio = 0f;

                foreach (var attacker in adjacentEmpires)
                {
                    var attackStrength = CalculateAttackStrength(attacker, weakEmpire);
                    var defenseStrength = empireStrengths[weakEmpire];
                    var ratio = defenseStrength > 0 ? attackStrength / defenseStrength : float.MaxValue;

                    // Need 2x advantage to conquer
                    if (ratio > 2f && ratio > bestRatio)
                    {
                        bestRatio = ratio;
                        bestAttacker = attacker;
                    }
                }

                if (bestAttacker != null)
                {
                    // Transfer chunks to attacker, maintaining contiguity
                    // Only transfer chunks that are adjacent to attacker's existing territory
                    // AND would not create overly elongated shapes
                    var chunksToTransfer = weakEmpire.OwnedChunks.ToList();
                    var transferredCount = 0;

                    // Calculate attacker's current bounding box
                    var attackerMinX = bestAttacker.OwnedChunks.Min(c => c.x);
                    var attackerMaxX = bestAttacker.OwnedChunks.Max(c => c.x);
                    var attackerMinY = bestAttacker.OwnedChunks.Min(c => c.y);
                    var attackerMaxY = bestAttacker.OwnedChunks.Max(c => c.y);

                    // Prioritize chunks by how well they fit (adjacent count + shape improvement)
                    var candidateChunks = chunksToTransfer
                        .Select(chunk =>
                        {
                            var neighbors = TerrainQueryService.GetNeighborChunks(chunk);
                            var adjacentToAttacker = neighbors.Count(n => bestAttacker.OwnedChunks.Contains(n));
                            if (adjacentToAttacker == 0) return (chunk, score: -1f);

                            // Calculate how much this chunk would stretch the territory
                            var newMinX = Mathf.Min(attackerMinX, chunk.x);
                            var newMaxX = Mathf.Max(attackerMaxX, chunk.x);
                            var newMinY = Mathf.Min(attackerMinY, chunk.y);
                            var newMaxY = Mathf.Max(attackerMaxY, chunk.y);
                            var newWidth = newMaxX - newMinX + 1;
                            var newHeight = newMaxY - newMinY + 1;
                            var newAspectRatio = (float)Mathf.Max(newWidth, newHeight) / Mathf.Max(1, Mathf.Min(newWidth, newHeight));

                            // Prefer chunks with more adjacent neighbors and better aspect ratio
                            // Score: adjacentCount (0-4) minus aspect ratio penalty
                            var score = adjacentToAttacker * 2f - (newAspectRatio > 2f ? (newAspectRatio - 2f) * 3f : 0f);
                            return (chunk, score);
                        })
                        .Where(x => x.score >= 0)
                        .OrderByDescending(x => x.score)
                        .ToList();

                    // Transfer chunks in priority order, re-evaluating each time
                    foreach (var (chunk, _) in candidateChunks)
                    {
                        if (!chunksToTransfer.Contains(chunk)) continue;

                        // Re-check adjacency (might have changed due to previous transfers)
                        bool isAdjacentToAttacker = TerrainQueryService.GetNeighborChunks(chunk)
                            .Any(n => bestAttacker.OwnedChunks.Contains(n));

                        if (isAdjacentToAttacker)
                        {
                            // Check if taking this chunk would make shape too elongated
                            var newMinX = Mathf.Min(attackerMinX, chunk.x);
                            var newMaxX = Mathf.Max(attackerMaxX, chunk.x);
                            var newMinY = Mathf.Min(attackerMinY, chunk.y);
                            var newMaxY = Mathf.Max(attackerMaxY, chunk.y);
                            var newWidth = newMaxX - newMinX + 1;
                            var newHeight = newMaxY - newMinY + 1;
                            var newAspectRatio = (float)Mathf.Max(newWidth, newHeight) / Mathf.Max(1, Mathf.Min(newWidth, newHeight));

                            // Skip if aspect ratio would become too bad (>3)
                            if (newAspectRatio > 3f) continue;

                            weakEmpire.OwnedChunks.Remove(chunk);
                            bestAttacker.OwnedChunks.Add(chunk);
                            empireTree.ChunkToEmpire[chunk] = bestAttacker;
                            chunksToTransfer.Remove(chunk);
                            transferredCount++;

                            // Record in history
                            history?.RecordWarConquest(chunk, bestAttacker.Id, weakEmpire.Id);

                            // Update bounding box
                            attackerMinX = newMinX;
                            attackerMaxX = newMaxX;
                            attackerMinY = newMinY;
                            attackerMaxY = newMaxY;
                        }
                    }

                    // Any remaining chunks are not connected to attacker - leave them or find other attacker
                    if (chunksToTransfer.Count > 0)
                    {
                        Debug.Log($"[EmpireWars] {chunksToTransfer.Count} chunks from Empire {weakEmpire.Id} " +
                            "could not be transferred (not adjacent to attacker)");
                    }

                    if (transferredCount > 0)
                    {
                        conqueredCount++;
                        Debug.Log($"[EmpireWars] Empire {weakEmpire.Id} lost {transferredCount} chunks to Empire {bestAttacker.Id} (ratio: {bestRatio:F1})");
                    }

                    // After transferring adjacent chunks, check for newly created enclaves
                    // These are chunks still owned by weakEmpire but now surrounded by attacker
                    var remainingChunks = weakEmpire.OwnedChunks.ToList();
                    var enclavesClaimed = 0;

                    foreach (var chunk in remainingChunks)
                    {
                        if (IsChunkSurroundedByEmpire(chunk, bestAttacker, empireTree))
                        {
                            weakEmpire.OwnedChunks.Remove(chunk);
                            bestAttacker.OwnedChunks.Add(chunk);
                            empireTree.ChunkToEmpire[chunk] = bestAttacker;
                            enclavesClaimed++;
                            history?.RecordWarConquest(chunk, bestAttacker.Id, weakEmpire.Id);
                        }
                    }

                    if (enclavesClaimed > 0)
                    {
                        Debug.Log($"[EmpireWars] Empire {bestAttacker.Id} also claimed {enclavesClaimed} enclave chunks from Empire {weakEmpire.Id}");
                    }
                }
            }

            // Cleanup empty empires
            _cleanup.CleanupEmptyEmpires(empireTree, coveragePoints, coverageChunks);

            if (conqueredCount > 0)
            {
                Debug.Log($"[EmpireWars] {conqueredCount} empires conquered, {empireTree.AllNodes.Count} remaining");
            }
        }

        /// <summary>
        /// Calculate empire's defensive strength.
        /// </summary>
        public float CalculateDefenseStrength(EmpireExpansionTree empireTree, EmpireExpansionTree.Node empire)
        {
            if (empire.OwnedChunks.Count == 0) return 0;

            float strength = empire.OwnedChunks.Count; // Base = size

            // Elevation bonus
            var avgElevation = empire.OwnedChunks.Average(c => _terrain.GetChunkElevation(c));
            if (_settings.UseParameterCurves && _settings.ElevationDefenseCurve != null)
                strength += _settings.ElevationDefenseCurve.Evaluate(avgElevation);
            else
                strength += avgElevation * _settings.ElevationDefenseBonus;

            // Island bonus
            if (IsIslandEmpire(empire))
            {
                strength *= _settings.IslandDefenseBonus;
            }

            // Coastal bonus
            var coastalRatio = GetCoastalRatio(empire);
            strength *= (1f + coastalRatio * 0.5f);

            // Chokepoint bonus
            if (_settings.DetectChokepoints)
            {
                var chokepointCount = empire.OwnedChunks.Count(c => empireTree.ChokepointChunks.Contains(c));
                strength += chokepointCount * _settings.ChokepointDefenseBonus;
            }

            // Biome defense bonuses
            if (_settings.UseBiomeCosts)
            {
                var avgBiomeBonus = empire.OwnedChunks.Average(c => _settings.BiomeCosts.GetDefenseBonus(_terrain.GetChunkBiome(c)));
                strength *= avgBiomeBonus;
            }

            // Influence decay - edges are weaker
            if (_settings.UseInfluenceDecay)
            {
                var avgInfluence = empire.OwnedChunks.Average(c => GetChunkInfluence(empire, c));
                strength *= avgInfluence;
            }

            return strength;
        }

        /// <summary>
        /// Calculate attack strength against a target empire.
        /// </summary>
        public float CalculateAttackStrength(EmpireExpansionTree.Node attacker, EmpireExpansionTree.Node defender)
        {
            float strength = attacker.OwnedChunks.Count;

            // Water crossing penalty
            var crossingPenalty = CalculateCrossingPenalty(attacker, defender);
            strength /= crossingPenalty;

            // Elevation disadvantage
            var attackerElevation = _terrain.GetChunkElevation(attacker.Chunk);
            var defenderElevation = _terrain.GetChunkElevation(defender.Chunk);
            if (defenderElevation > attackerElevation)
            {
                var elevDiff = defenderElevation - attackerElevation;
                if (_settings.UseParameterCurves && _settings.ElevationDefenseCurve != null)
                    strength /= (1f + _settings.ElevationDefenseCurve.Evaluate(elevDiff));
                else
                    strength /= (1f + elevDiff * _settings.ElevationDefenseBonus);
            }

            return strength;
        }

        /// <summary>
        /// Calculate crossing penalty between two empires.
        /// </summary>
        public float CalculateCrossingPenalty(EmpireExpansionTree.Node attacker, EmpireExpansionTree.Node defender)
        {
            // Find border chunks between attacker and defender
            var borderPairs = new List<(Vector2Int attacker, Vector2Int defender)>();
            foreach (var attackerChunk in attacker.OwnedChunks)
            {
                foreach (var neighbor in TerrainQueryService.GetNeighborChunks(attackerChunk))
                {
                    if (defender.OwnedChunks.Contains(neighbor))
                    {
                        borderPairs.Add((attackerChunk, neighbor));
                    }
                }
            }

            if (borderPairs.Count > 0)
            {
                // Check if there's an inland water border (river/lake/swamp crossing)
                var hasInlandWaterAtBorder = borderPairs.Any(pair => HasInlandWaterBorder(pair.attacker, pair.defender));
                if (hasInlandWaterAtBorder)
                    return _settings.InlandWaterCrossingPenalty;

                return 1f; // Direct land border, no penalty
            }

            // No shared border - must cross ocean
            return _settings.OceanCrossingPenalty;
        }

        /// <summary>
        /// Check if there's an inland water border between two adjacent chunks.
        /// Returns true if one chunk has inland water tiles and the other does not.
        /// </summary>
        public bool HasInlandWaterBorder(Vector2Int from, Vector2Int to)
        {
            if (_chunksWithInlandWaterTiles == null) return false;

            return _chunksWithInlandWaterTiles.Contains(from) != _chunksWithInlandWaterTiles.Contains(to);
        }

        /// <summary>
        /// Check if empire is completely surrounded by water.
        /// </summary>
        public bool IsIslandEmpire(EmpireExpansionTree.Node empire)
        {
            if (_landChunks == null) return false;

            foreach (var chunk in empire.OwnedChunks)
            {
                foreach (var neighbor in TerrainQueryService.GetNeighborChunks(chunk))
                {
                    if (_landChunks.Contains(neighbor) && !empire.OwnedChunks.Contains(neighbor))
                        return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Get ratio of coastal chunks to total.
        /// </summary>
        public float GetCoastalRatio(EmpireExpansionTree.Node empire)
        {
            if (empire.OwnedChunks.Count == 0 || _landChunks == null) return 0;

            var coastalCount = empire.OwnedChunks.Count(chunk =>
                TerrainQueryService.GetNeighborChunks(chunk).Any(n => !_landChunks.Contains(n)));

            return (float)coastalCount / empire.OwnedChunks.Count;
        }

        /// <summary>
        /// Get influence at a chunk based on distance from empire center.
        /// </summary>
        public float GetChunkInfluence(EmpireExpansionTree.Node empire, Vector2Int chunk)
        {
            if (!_settings.UseInfluenceDecay) return 1f;

            var distance = Vector2Int.Distance(empire.Chunk, chunk);
            var decay = 1f - (distance * _settings.InfluenceDecayRate);
            return Mathf.Max(_settings.MinInfluence, decay);
        }

        /// <summary>
        /// Check if a chunk is completely surrounded by territory of a specific empire.
        /// Used to detect enclaves created during war conquest.
        /// </summary>
        private bool IsChunkSurroundedByEmpire(Vector2Int chunk, EmpireExpansionTree.Node empire,
            EmpireExpansionTree empireTree)
        {
            empireTree.ChunkToEmpire.TryGetValue(chunk, out var chunkOwner);

            foreach (var neighbor in TerrainQueryService.GetNeighborChunks(chunk))
            {
                // Only check land chunks
                if (_landChunks == null || !_landChunks.Contains(neighbor))
                    continue;

                // Get the owner of this neighbor
                if (!empireTree.ChunkToEmpire.TryGetValue(neighbor, out var neighborOwner))
                {
                    // Unclaimed land neighbor - not surrounded
                    return false;
                }

                // If neighbor is owned by the same empire as the chunk, that's fine
                if (neighborOwner == chunkOwner)
                    continue;

                // If neighbor is NOT owned by the surrounding empire, not fully surrounded
                if (neighborOwner != empire)
                    return false;
            }

            return true;
        }
    }
}