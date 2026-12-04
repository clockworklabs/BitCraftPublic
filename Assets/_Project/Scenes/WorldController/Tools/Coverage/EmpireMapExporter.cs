using System.Collections.Generic;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Service for exporting empire data to GlobalEmpireMapData format.
    /// Used for rendering empires on the global world map.
    /// </summary>
    public class EmpireMapExporter
    {
        private readonly TerrainQueryService _terrain;

        public EmpireMapExporter(TerrainQueryService terrain)
        {
            _terrain = terrain;
        }

        /// <summary>
        /// Generate GlobalEmpireMapData from empire tree for map rendering.
        /// </summary>
        /// <returns>GlobalEmpireMapData ready to pass to GlobalWorldMapRenderer.UpdateEmpireMapData()</returns>
        public GlobalEmpireMapData GenerateGlobalEmpireMapData(EmpireExpansionTree empireTree)
        {
            if (empireTree == null || empireTree.AllNodes.Count == 0)
            {
                Debug.LogWarning("[EmpireMapExporter] No empire tree data to export");
                return null;
            }

            // Match WorldMapClient's EmpireMapperSettings.ChunkWidthMegaHex from appsettings.json
            const int megaHexesPerChunk = 10;

            // Use TerrainChunkState.MaxNumChunkWidth - this is set via ExplorationChunksState.SetTotalChunks()
            // when the world controller connects (see T_WorldControllerConnection.cs)
            var worldSize = TerrainChunkState.MaxNumChunkWidth;
            var megaHexWidth = worldSize * megaHexesPerChunk;
            var arraySize = megaHexWidth * megaHexWidth;

            // Check if we have terrain data for land type lookup
            // Both terrain and empire should use the same megaHexesPerChunk (10) and iteration order
            var cachedTerrainMapData = _terrain.CachedTerrainMapData;
            var hasTerrainData = cachedTerrainMapData != null &&
                                  cachedTerrainMapData.Hexes != null &&
                                  cachedTerrainMapData.Hexes.Count > 0;
            var terrainHexCount = hasTerrainData ? cachedTerrainMapData.Hexes.Count : 0;
            var terrainMegaHexesPerChunk = hasTerrainData ? cachedTerrainMapData.MegaHexesPerChunk : 0;

            // Check if terrain data matches empire data size - if not, we can't use it directly
            var canUseTerrainData = hasTerrainData && terrainHexCount == arraySize;
            if (hasTerrainData && !canUseTerrainData)
            {
                Debug.LogWarning("[EmpireMapExporter] Terrain data size mismatch! " +
                    $"Terrain has {terrainHexCount} hexes (megaHexesPerChunk={terrainMegaHexesPerChunk}), " +
                    $"but empire needs {arraySize} hexes (megaHexesPerChunk={megaHexesPerChunk}). " +
                    "Falling back to land=1 for all hexes.");
            }

            Debug.Log($"[EmpireMapExporter] Empire map generation: worldSize={worldSize}, " +
                $"megaHexesPerChunk={megaHexesPerChunk}, megaHexWidth={megaHexWidth}, arraySize={arraySize}, " +
                $"canUseTerrainData={canUseTerrainData}, terrainHexCount={terrainHexCount}");

            // Step 1: Build empire ID lookup using AllNodes order for consistent IDs.
            // When nodes have a real DB EmpireEntityId, use it so the renderer can
            // look up actual emblem colors and multiple watchtowers in the same empire
            // share one color on the map.
            var nodeToEmpireId = new Dictionary<EmpireExpansionTree.Node, ulong>();
            var empiresWithChunks = new HashSet<EmpireExpansionTree.Node>(empireTree.ChunkToEmpire.Values);

            ulong nextEmpireId = 1;

            // Iterate AllNodes to ensure consistent ordering (not HashSet which is undefined)
            foreach (var node in empireTree.AllNodes)
            {
                // Only include empires that actually have chunks in ChunkToEmpire
                if (!empiresWithChunks.Contains(node)) continue;

                if (node.EmpireEntityId != 0)
                {
                    // Use the actual DB empire entity ID; the renderer can look up
                    // emblem colors via EmpireState.TryGet(empireEntityId)
                    nodeToEmpireId[node] = node.EmpireEntityId;
                }
                else
                {
                    // Tool-generated node: assign a sequential ID that won't collide
                    // with DB entity IDs (they're typically very large)
                    nodeToEmpireId[node] = nextEmpireId++;
                }
            }

            Debug.Log($"[EmpireMapExporter] {nodeToEmpireId.Count} empires with chunks in ChunkToEmpire, {empireTree.ChunkToEmpire.Count} total chunks");

            var empireMapData = new GlobalEmpireMapData(megaHexesPerChunk, textStrokeWidth: 0.5f);

            int filledCount = 0;
            int arrayIndex = 0;

            // Match EXACTLY what EmpireMapper.SaveData() does:
            // - Iterate x outer, z inner
            // - SWAP: newX = z, newZ = x
            // - Use simple linear normalization with rowScale for empire: 
            //   u = (pixel + 0.5) / imageScale
            //   v = (pixel + 0.5) / imageScale * OneDivSqrt3Div2

            // Empire uses rowScale = 1 / (sqrt(3) / 2) ≈ 1.1547 (see CoordinateUtilities.GetChunk)
            const float OneDivSqrt3Div2 = 1.1547005383792517f; // 1 / (sqrt(3) / 2) = 2 / sqrt(3)

            // Iterate in same order as TerrainMapper: x outer, z inner
            for (var x = 0; x < megaHexWidth; x++)
            {
                for (var z = 0; z < megaHexWidth; z++)
                {
                    // SWAP coordinates exactly like TerrainMapper does
                    var newX = z;
                    var newZ = x;

                    // Simple linear normalization with rowScale for empire
                    var u = (newX + 0.5f) / megaHexWidth;
                    var v = (newZ + 0.5f) / megaHexWidth * OneDivSqrt3Div2;
                    u = Mathf.Clamp01(u);
                    v = Mathf.Clamp01(v);

                    // Convert to chunk coordinates
                    var chunkX = Mathf.Clamp((int)(u * worldSize), 0, worldSize - 1);
                    var chunkZ = Mathf.Clamp((int)(v * worldSize), 0, worldSize - 1);
                    var gameChunk = new Vector2Int(chunkX, chunkZ);

                    // Get land type from terrain data (same array index = same iteration order)
                    byte landType = 1; // Default to land if no terrain data
                    if (canUseTerrainData)
                    {
                        landType = cachedTerrainMapData.Hexes[arrayIndex].LandType;
                    }

                    // Look up empire from ChunkToEmpire (single source of truth)
                    ulong empireId = 0;
                    if (empireTree.ChunkToEmpire.TryGetValue(gameChunk, out var empire))
                    {
                        if (nodeToEmpireId.TryGetValue(empire, out var foundEmpireId))
                        {
                            empireId = foundEmpireId;
                            filledCount++;
                        }
                    }

                    empireMapData.AddHex(new GWM_EmpireHex(empireId, landType));
                    arrayIndex++;
                }
            }

            Debug.Log($"[EmpireMapExporter] Generated GlobalEmpireMapData: {empireTree.AllNodes.Count} empires, " +
                $"{filledCount} hexes with empires, array size {arraySize} ({megaHexWidth}x{megaHexWidth})");

            return empireMapData;
        }
    }
}