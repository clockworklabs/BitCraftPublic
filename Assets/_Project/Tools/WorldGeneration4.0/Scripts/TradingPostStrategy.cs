// using BitCraft.WorldGeneration.Terrain;
// using System;
// using System.Collections.Generic;
// using Unity.Collections;
// using UnityEngine;
// using Bitcraft;
//
// namespace BitCraft.WorldGeneration.EntitiesPlacement
// {
//     [CreateAssetMenu(fileName = "trading-post",
//         menuName = "BitCraft/World Generation/Entities/Strategies/Trading Post")]
//     public class TradingPostPass : Pass
//     {
//         [SerializeField] private int flatAreaRadius = 1;
//         private int FlatAreaRadius => flatAreaRadius;
//
//         [SerializeField] private int minDistanceBetweenTradingPosts = 20;
//         private int MinDistanceBetweenTradingPosts => minDistanceBetweenTradingPosts;
//
//         [SerializeField] private int minSpawnableDistanceToTradingPost = 20;
//         private int MinSpawnableDistanceToTradingPost => minSpawnableDistanceToTradingPost;
//
//         [SerializeField] private int attempts = 30;
//         private int Attempts => attempts;
//
//         [Space]
//
//         [SerializeField] private int zoningTypeRadius = 3;
//         private int ZoningTypeRadius => zoningTypeRadius;
//
//
//         [SerializeField] private int takenRadius = 2;
//         private int TakenRadius => takenRadius;
//
//         protected override void GenerateInternal(WorldTerrain terrain, NativeArray<OffsetCoordinates> coordinates,
//             NativeList<int> availableIndices, NativeArray<bool> taken)
//         {
//             ValidIndices validIndices = GetValidIndices(terrain, coordinates, availableIndices);
//             List<HexCoordinates> queue = new List<HexCoordinates>();
//             while (validIndices.Count > 0)
//             {
//                 int randomIndex = Random.Int(validIndices.Count);
//                 HexCoordinates hex = Take(randomIndex, validIndices, terrain, coordinates, availableIndices, taken);
//                 queue.Add(hex);
//
//                 while (queue.Count > 0)
//                 {
//                     randomIndex = Random.Int(queue.Count);
//                     hex = queue[randomIndex];
//                     queue.RemoveAt(randomIndex);
//
//                     for (int i = 0; i < Attempts; i++)
//                     {
//                         int neighborRadius = Random.Int(MinDistanceBetweenTradingPosts,
//                             MinDistanceBetweenTradingPosts * 2);
//                         int neighborRingIndex = Random.Int(GetRingSize(neighborRadius));
//                         HexCoordinates neighborHex = GetRingNeighbor(hex, neighborRadius, neighborRingIndex);
//                         if (Take(neighborHex, validIndices, terrain, coordinates, availableIndices, taken))
//                         {
//                             queue.Add(neighborHex);
//                             queue.Add(hex);
//                             break;
//                         }
//                     }
//                 }
//             }
//         }
//
//         private HexCoordinates Take(int validIndex, ValidIndices validIndices, WorldTerrain terrain,
//             NativeArray<OffsetCoordinates> coordinates, NativeList<int> availableIndices, NativeArray<bool> taken)
//         {
//             int index = validIndices.GetIndexAt(validIndex);
//             validIndices.RemoveAt(validIndex);
//             taken[index] = true;
//
//             int coordinateIndex = availableIndices[index];
//
//             OffsetCoordinates offset = coordinates[coordinateIndex];
//             HexCoordinates hex = HexCoordinates.FromOffsetCoordinates(offset.X, offset.Z);
//             for (int i = validIndices.Count - 1; i >= 0; i--)
//             {
//                 int otherIndex = validIndices.GetIndexAt(i);
//                 int otherCoordinateIndex = availableIndices[otherIndex];
//                 OffsetCoordinates otherOffset = coordinates[otherCoordinateIndex];
//                 HexCoordinates otherHex = HexCoordinates.FromOffsetCoordinates(otherOffset.X, otherOffset.Z);
//                 if (hex.DistanceTo(otherHex) < MinDistanceBetweenTradingPosts * 3)
//                 {
//                     validIndices.RemoveAt(i);
//                 }
//                 if (hex.DistanceTo(otherHex) < TakenRadius)
//                 {
//                     taken[otherIndex] = true;
//                 }
//             }
//
//             HexCoordinates terrainHex = hex.TerrainCoordinates().Item1;
//             OffsetCoordinates terrainOffset = terrainHex.ToOffsetCoordinates();
//             terrain.Get(terrainOffset).ZoningType = ZoningTypes.TradingPost;
//             ApplyToTerrainNeighbors(terrainOffset, MinSpawnableDistanceToTradingPost, terrain,
//                 (cell) => cell.ZoningType = ZoningTypes.None);
//             ApplyToTerrainNeighbors(terrainOffset, ZoningTypeRadius, terrain,
//                 (cell) => cell.ZoningType = ZoningTypes.BuildingNotAllowed);
//
//             return hex;
//         }
//
//         private bool Take(HexCoordinates hex, ValidIndices validIndices, WorldTerrain terrain,
//             NativeArray<OffsetCoordinates> coordinates, NativeList<int> availableIndices, NativeArray<bool> taken)
//         {
//             int index = validIndices.GetIndexFromCoordinates(hex);
//             if (index >= 0)
//             {
//                 Take(index, validIndices, terrain, coordinates, availableIndices, taken);
//                 return true;
//             }
//
//             return false;
//         }
//
//         private ValidIndices GetValidIndices(WorldTerrain terrain, NativeArray<OffsetCoordinates> coordinates,
//             NativeList<int> availableIndices)
//         {
//             ValidIndices validIndices = new ValidIndices();
//             for (int i = 0, n = availableIndices.Length; i < n; i++)
//             {
//                 int coordinateIndex = availableIndices[i];
//                 OffsetCoordinates offset = coordinates[coordinateIndex];
//                 HexCoordinates hex = HexCoordinates.FromOffsetCoordinates(offset.X, offset.Z);
//                 if (!hex.IsCenter())
//                 {
//                     continue;
//                 }
//
//                 HexCoordinates terrainHex = hex.TerrainCoordinates().Item1;
//                 OffsetCoordinates terrainOffset = terrainHex.ToOffsetCoordinates();
//                 TerrainCellState cell = terrain.Get(terrainOffset);
//                 if (cell.ZoningType != ZoningTypes.PlayerStartCell)
//                 {
//                     continue;
//                 }
//
//                 bool flat = CheckNeighbors(terrainOffset, FlatAreaRadius, terrain,
//                     (c) => c.Elevation == cell.Elevation);
//                 if (!flat)
//                 {
//                     continue;
//                 }
//
//                 validIndices.AddIndex(i, hex);
//             }
//
//             Debug.Log("Valid indices: " + validIndices.Count);
//
//             return validIndices;
//         }
//
//         private int GetRingSize(int radius)
//         {
//             if (radius < 1)
//             {
//                 throw new ArgumentException("radius must be higher than 0");
//             }
//
//             return radius * 6;
//         }
//
//         private HexCoordinates GetRingNeighbor(HexCoordinates coordinates, int radius, int targetIndex)
//         {
//             if (radius < 1)
//             {
//                 throw new ArgumentException("radius must be higher than 0");
//             }
//
//             HexDirection direction = HexDirection.Ne;
//             HexCoordinates neighbor = coordinates.Neighbor(direction, radius);
//             int index = 0;
//             if (index == targetIndex)
//             {
//                 return neighbor;
//             }
//
//             direction = direction.NextFlat().NextFlat();
//             for (var i = 0; i < 6; i++)
//             {
//                 for (var j = 0; j < radius; j++)
//                 {
//                     index++;
//                     neighbor = neighbor.Neighbor(direction);
//                     if (index == targetIndex)
//                     {
//                         return neighbor;
//                     }
//                 }
//
//                 direction = direction.NextFlat();
//             }
//
//             return neighbor;
//         }
//
//         private bool CheckNeighbors(OffsetCoordinates start, int radius, WorldTerrain terrain,
//             Predicate<TerrainCellState> predicate)
//         {
//             if (radius < 1)
//             {
//                 throw new ArgumentException("radius must be higher than 0");
//             }
//
//             HexCoordinates hex = HexCoordinates.FromOffsetCoordinates(start.X, start.Z);
//
//             for (int r = 1; r <= radius; r++)
//             {
//                 HexDirection direction = HexDirection.Ne;
//                 HexCoordinates neighbor = hex.Neighbor(direction, r);
//                 TerrainCellState cell = terrain.Get(neighbor.ToOffsetCoordinates());
//                 if (cell != null && !predicate(cell))
//                 {
//                     return false;
//                 }
//
//                 direction = direction.NextFlat().NextFlat();
//                 for (var i = 0; i != 6; i++)
//                 {
//                     for (var j = 0; j != r; j++)
//                     {
//                         neighbor = neighbor.Neighbor(direction);
//                         cell = terrain.Get(neighbor.ToOffsetCoordinates());
//                         if (cell != null && !predicate(cell))
//                         {
//                             return false;
//                         }
//                     }
//
//                     direction = direction.NextFlat();
//                 }
//             }
//
//             return true;
//         }
//
//         private void ApplyToTerrainNeighbors(OffsetCoordinates start, int radius, WorldTerrain terrain,
//             Action<TerrainCellState> action)
//         {
//             if (radius < 1)
//             {
//                 throw new ArgumentException("radius must be higher than 0");
//             }
//
//             HexCoordinates hex = HexCoordinates.FromOffsetCoordinates(start.X, start.Z);
//
//             for (int r = 1; r <= radius; r++)
//             {
//                 HexDirection direction = HexDirection.Ne;
//                 HexCoordinates neighbor = hex.Neighbor(direction, r);
//                 TerrainCellState cell = terrain.Get(neighbor.ToOffsetCoordinates());
//                 if (cell != null)
//                 {
//                     action(cell);
//                 }
//
//                 direction = direction.NextFlat().NextFlat();
//                 for (var i = 0; i != 6; i++)
//                 {
//                     for (var j = 0; j != r; j++)
//                     {
//                         neighbor = neighbor.Neighbor(direction);
//                         cell = terrain.Get(neighbor.ToOffsetCoordinates());
//                         if (cell != null)
//                         {
//                             action(cell);
//                         }
//                     }
//
//                     direction = direction.NextFlat();
//                 }
//             }
//         }
//
//         private class ValidIndices
//         {
//             private List<int> Indices { get; } = new List<int>();
//             private Dictionary<HexCoordinates, int> Dictionary0 { get; } = new Dictionary<HexCoordinates, int>();
//             private Dictionary<int, HexCoordinates> Dictionary1 { get; } = new Dictionary<int, HexCoordinates>();
//
//             public int Count => Indices.Count;
//
//             public void AddIndex(int index, HexCoordinates coordinates)
//             {
//                 int i = Indices.Count;
//                 Indices.Add(index);
//
//                 Dictionary0[coordinates] = i;
//                 Dictionary1[i] = coordinates;
//             }
//
//             public int GetIndexAt(int i) => Indices[i];
//
//             public void RemoveAt(int i)
//             {
//                 int lastI = Indices.Count - 1;
//
//                 HexCoordinates coordinates = Dictionary1[i];
//                 HexCoordinates last = Dictionary1[lastI];
//
//                 Dictionary0.Remove(coordinates);
//                 Dictionary0[last] = i;
//
//                 Dictionary1.Remove(lastI);
//                 Dictionary1[i] = last;
//
//                 Indices.RemoveAtSwapBack(i);
//             }
//
//             public int GetIndexFromCoordinates(HexCoordinates coordinates)
//             {
//                 if (!Dictionary0.ContainsKey(coordinates))
//                 {
//                     return -1;
//                 }
//
//                 return Dictionary0[coordinates];
//             }
//         }
//     }
// }