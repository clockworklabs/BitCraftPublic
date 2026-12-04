using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Data structure for tracking empire expansion hierarchy and chunk ownership.
    /// Each node represents a separate empire (watchtower) that owns a blob of chunks.
    /// </summary>
    [Serializable]
    public class EmpireExpansionTree
    {
        /// <summary>
        /// Represents a single empire (watchtower) in the expansion tree.
        /// Each node is its own separate empire with a unique ID.
        /// </summary>
        [Serializable]
        public class Node
        {
            public int Id;

            /// <summary>
            /// Actual DB empire entity ID (set when loading from database, 0 otherwise).
            /// Multiple watchtower nodes can share the same EmpireEntityId.
            /// </summary>
            public ulong EmpireEntityId;

            /// <summary>
            /// DB watchtower entity ID (set when loading from database, 0 otherwise).
            /// Used for committing chunk assignments via AdminAssignEmpireChunks.
            /// </summary>
            public ulong WatchtowerEntityId;

            /// <summary>
            /// Chunk coordinate where this empire's watchtower is located.
            /// </summary>
            public Vector2Int Chunk;

            /// <summary>
            /// World position of the watchtower.
            /// </summary>
            public Vector3 WorldPosition;

            /// <summary>
            /// The empire that spawned this one (algorithmic parent, NOT same empire).
            /// Null for mother empires.
            /// </summary>
            public Node SpawnedFrom;

            /// <summary>
            /// Empires that were spawned from this one's expansion.
            /// </summary>
            public List<Node> SpawnedChildren = new List<Node>();

            public HashSet<Vector2Int> OwnedChunks = new HashSet<Vector2Int>();

            /// <summary>
            /// Path from spawning node to this node (for visualization only).
            /// Stored as chunk coordinates.
            /// </summary>
            public List<Vector2Int> PathFromSpawner = new List<Vector2Int>();

            /// <summary>
            /// Cumulative expansion cost to reach this node from the root.
            /// </summary>
            public float ExpansionCost;

            public bool IsMother => SpawnedFrom == null;

            /// <summary>
            /// Color index assigned by graph coloring (ensures adjacent empires have different indices).
            /// </summary>
            public int ColorIndex;

            /// <summary>
            /// Assigned color for visualization (set by graph coloring algorithm).
            /// </summary>
            public Color Color = Color.white;

            // === Incremental bounding box for owned chunks ===
            // Avoids O(k) iteration in CalculateCostFromEmpireCenter per frontier node.
            // Only maintained during flood fill; not kept current during post-processing.
            public int BoundsMinX = int.MaxValue;
            public int BoundsMaxX = int.MinValue;
            public int BoundsMinY = int.MaxValue;
            public int BoundsMaxY = int.MinValue;

            /// <summary>
            /// Update the incremental bounding box when a chunk is added to this empire.
            /// Call this whenever OwnedChunks.Add() is called during flood fill.
            /// </summary>
            public void UpdateBoundsForChunk(Vector2Int chunk)
            {
                if (chunk.x < BoundsMinX) BoundsMinX = chunk.x;
                if (chunk.x > BoundsMaxX) BoundsMaxX = chunk.x;
                if (chunk.y < BoundsMinY) BoundsMinY = chunk.y;
                if (chunk.y > BoundsMaxY) BoundsMaxY = chunk.y;
            }

            /// <summary>
            /// Get all descendants of this node (children, grandchildren, etc.)
            /// </summary>
            public IEnumerable<Node> GetAllDescendants()
            {
                foreach (var child in SpawnedChildren)
                {
                    yield return child;
                    foreach (var descendant in child.GetAllDescendants())
                    {
                        yield return descendant;
                    }
                }
            }
        }

        /// <summary>
        /// Initial seed empires (no spawner).
        /// </summary>
        public List<Node> MotherNodes = new List<Node>();

        /// <summary>
        /// ALL empires (mothers + all spawned children).
        /// </summary>
        public List<Node> AllNodes = new List<Node>();

        /// <summary>
        /// Chunk-level parent tracking for path reconstruction.
        /// Key = chunk, Value = chunk it was expanded FROM.
        /// </summary>
        public Dictionary<Vector2Int, Vector2Int> ChunkParentMap = new Dictionary<Vector2Int, Vector2Int>();

        public Dictionary<Vector2Int, Node> ChunkToEmpire = new Dictionary<Vector2Int, Node>();

        /// <summary>
        /// Paths showing how empires spawned from each other (for visualization).
        /// </summary>
        public List<SpawnPath> SpawnPaths = new List<SpawnPath>();

        /// <summary>
        /// Order in which chunks were claimed (for replay/animation).
        /// </summary>
        public List<Vector2Int> ExpansionOrder = new List<Vector2Int>();

        public HashSet<Vector2Int> ChokepointChunks = new HashSet<Vector2Int>();

        public int EmpireCount => AllNodes.Count;

        public Node FindOwner(Vector2Int chunk)
        {
            return ChunkToEmpire.TryGetValue(chunk, out var owner) ? owner : null;
        }

        public List<Node> GetAdjacentEmpires(Node empire)
        {
            var adjacentChunks = new HashSet<Vector2Int>();
            foreach (var chunk in empire.OwnedChunks)
            {
                foreach (var neighbor in GetNeighborChunks(chunk))
                {
                    if (!empire.OwnedChunks.Contains(neighbor))
                        adjacentChunks.Add(neighbor);
                }
            }

            var adjacentEmpires = new HashSet<Node>();
            foreach (var chunk in adjacentChunks)
            {
                if (ChunkToEmpire.TryGetValue(chunk, out var neighbor) && neighbor != empire)
                {
                    adjacentEmpires.Add(neighbor);
                }
            }

            return adjacentEmpires.ToList();
        }

        private static IEnumerable<Vector2Int> GetNeighborChunks(Vector2Int chunk)
        {
            yield return new Vector2Int(chunk.x + 1, chunk.y);
            yield return new Vector2Int(chunk.x - 1, chunk.y);
            yield return new Vector2Int(chunk.x, chunk.y + 1);
            yield return new Vector2Int(chunk.x, chunk.y - 1);
        }

        public void RebuildChunkMapping()
        {
            ChunkToEmpire.Clear();
            foreach (var node in AllNodes)
            {
                foreach (var chunk in node.OwnedChunks)
                {
                    ChunkToEmpire[chunk] = node;
                }
            }
        }

        public void Clear()
        {
            MotherNodes.Clear();
            AllNodes.Clear();
            ChunkParentMap.Clear();
            ChunkToEmpire.Clear();
            SpawnPaths.Clear();
            ExpansionOrder.Clear();
            ChokepointChunks.Clear();
        }
    }

    /// <summary>
    /// Represents a spawn path between parent and child empire (for visualization).
    /// </summary>
    [Serializable]
    public class SpawnPath
    {
        /// <summary>
        /// Empire that spawned (parent).
        /// </summary>
        public EmpireExpansionTree.Node FromNode;

        /// <summary>
        /// Empire that was spawned (child).
        /// </summary>
        public EmpireExpansionTree.Node ToNode;

        /// <summary>
        /// Path through chunk centers from parent to child.
        /// </summary>
        public List<Vector2Int> ChunkSequence = new List<Vector2Int>();
    }

    /// <summary>
    /// Child spawn point data during expansion.
    /// </summary>
    public struct ChildSpawnPoint
    {
        public Vector2Int Chunk;
        public List<Vector2Int> PathFromParent;
        public float Cost;
    }

    /// <summary>
    /// Type of event recorded in expansion history.
    /// </summary>
    public enum HistoryEventType
    {
        /// <summary>Initial flood fill claim during expansion.</summary>
        ChunkClaimed,
        /// <summary>New empire spawned (mother or child).</summary>
        NewEmpire,
        /// <summary>Chunk taken via war (fragment or empire war).</summary>
        WarConquest,
        /// <summary>Empire dissolved, chunks redistributed to neighbors.</summary>
        Dissolution,
        /// <summary>Enclave chunk reassigned to neighboring empire.</summary>
        EnclaveRemoved,
        /// <summary>Capital moved to new position (centroid repositioning).</summary>
        CapitalMoved
    }

    /// <summary>
    /// Records expansion history for replay/animation.
    /// </summary>
    [Serializable]
    public class ExpansionHistory
    {
        public List<HistoryFrame> Frames = new List<HistoryFrame>();

        /// <summary>
        /// A single frame in the expansion history.
        /// </summary>
        [Serializable]
        public struct HistoryFrame
        {
            public int FrameIndex;

            /// <summary>
            /// Chunk that was affected in this frame.
            /// </summary>
            public Vector2Int ChunkClaimed;

            /// <summary>
            /// Empire ID that now owns this chunk.
            /// </summary>
            public int OwnerEmpireId;

            /// <summary>
            /// Previous owner ID (for wars/dissolution - who lost the chunk).
            /// </summary>
            public int PreviousOwnerId;

            public HistoryEventType EventType;

            public bool IsNewEmpire;

            /// <summary>
            /// Location of new empire (if IsNewEmpire is true).
            /// </summary>
            public Vector2Int NewEmpireLocation;

            /// <summary>
            /// Old capital position (for CapitalMoved events).
            /// </summary>
            public Vector3 OldCapitalPosition;

            /// <summary>
            /// New capital position (for CapitalMoved events).
            /// </summary>
            public Vector3 NewCapitalPosition;
        }

        public void RecordChunkClaim(Vector2Int chunk, int empireId)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                ChunkClaimed = chunk,
                OwnerEmpireId = empireId,
                PreviousOwnerId = -1,
                EventType = HistoryEventType.ChunkClaimed,
                IsNewEmpire = false
            });
        }

        public void RecordNewEmpire(EmpireExpansionTree.Node empire)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                ChunkClaimed = empire.Chunk,
                OwnerEmpireId = empire.Id,
                PreviousOwnerId = -1,
                EventType = HistoryEventType.NewEmpire,
                IsNewEmpire = true,
                NewEmpireLocation = empire.Chunk,
                NewCapitalPosition = empire.WorldPosition  // Capture initial capital world position
            });
        }

        public void RecordWarConquest(Vector2Int chunk, int winnerId, int loserId)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                ChunkClaimed = chunk,
                OwnerEmpireId = winnerId,
                PreviousOwnerId = loserId,
                EventType = HistoryEventType.WarConquest,
                IsNewEmpire = false
            });
        }

        public void RecordDissolution(Vector2Int chunk, int newOwnerId, int dissolvedEmpireId)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                ChunkClaimed = chunk,
                OwnerEmpireId = newOwnerId,
                PreviousOwnerId = dissolvedEmpireId,
                EventType = HistoryEventType.Dissolution,
                IsNewEmpire = false
            });
        }

        public void RecordEnclaveRemoved(Vector2Int chunk, int newOwnerId, int previousOwnerId)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                ChunkClaimed = chunk,
                OwnerEmpireId = newOwnerId,
                PreviousOwnerId = previousOwnerId,
                EventType = HistoryEventType.EnclaveRemoved,
                IsNewEmpire = false
            });
        }

        /// <summary>
        /// Record a capital being moved to a new position (centroid repositioning).
        /// </summary>
        public void RecordCapitalMovement(int empireId, Vector3 oldPos, Vector3 newPos)
        {
            Frames.Add(new HistoryFrame
            {
                FrameIndex = Frames.Count,
                OwnerEmpireId = empireId,
                EventType = HistoryEventType.CapitalMoved,
                OldCapitalPosition = oldPos,
                NewCapitalPosition = newPos,
                IsNewEmpire = false
            });
        }

        /// <summary>
        /// Get the state at a specific point in history (0 = start, 1 = end).
        /// </summary>
        public (Dictionary<Vector2Int, int> chunks, HashSet<int> empires) GetStateAtTime(float t)
        {
            var chunks = new Dictionary<Vector2Int, int>();
            var empires = new HashSet<int>();

            if (Frames.Count == 0)
                return (chunks, empires);

            var frameIndex = Mathf.FloorToInt(t * (Frames.Count - 1));
            frameIndex = Mathf.Clamp(frameIndex, 0, Frames.Count - 1);

            for (int i = 0; i <= frameIndex; i++)
            {
                var frame = Frames[i];
                chunks[frame.ChunkClaimed] = frame.OwnerEmpireId;
                empires.Add(frame.OwnerEmpireId);
            }

            return (chunks, empires);
        }

        public void Clear()
        {
            Frames.Clear();
        }
    }

    /// <summary>
    /// Statistics for a single empire.
    /// </summary>
    [Serializable]
    public class EmpireStatistics
    {
        public int EmpireId;
        public int TotalChunks;
        public int CoastalChunks;
        public int InlandChunks;
        public float AverageElevation;
        public float TotalDefenseStrength;
        public float AverageInfluence;
        public int ChokepointsControlled;
        public int BorderChunks;
        public float CoastlineRatio;
        public float VulnerabilityScore;
        public List<int> AdjacentEmpireIds = new List<int>();
        public Dictionary<Biome, int> BiomeDistribution = new Dictionary<Biome, int>();

        /// <summary>
        /// Is this empire considered an island (completely surrounded by water)?
        /// </summary>
        public bool IsIsland;

        public override string ToString()
        {
            return $"Empire {EmpireId}: {TotalChunks} chunks, " +
                   $"Elev: {AverageElevation:F1}, " +
                   $"Defense: {TotalDefenseStrength:F1}, " +
                   $"Chokepoints: {ChokepointsControlled}" +
                   (IsIsland ? " [ISLAND]" : "");
        }
    }

    /// <summary>
    /// Frontier chunk during expansion.
    /// </summary>
    public struct FrontierChunk
    {
        public Vector2Int Chunk;
        public Vector2Int ExpandedFrom;
        public float CostFromCenter;
    }

    /// <summary>
    /// Node in multi-source Dijkstra search for child spawn points.
    /// Tracks which edge chunk originated the search for path reconstruction.
    /// </summary>
    public struct SpawnSearchNode
    {
        public Vector2Int Chunk;
        public Vector2Int ExpandedFrom;
        public Vector2Int SourceEdgeChunk;
    }

    /// <summary>
    /// Binary min-heap for efficient priority queue operations.
    /// O(log n) insert and extract-min vs O(n) for SortedList insert.
    /// </summary>
    internal class MinHeap<T>
    {
        private readonly List<(float Priority, T Item)> _data;

        public MinHeap()
        {
            _data = new List<(float Priority, T Item)>();
        }

        public MinHeap(int initialCapacity)
        {
            _data = new List<(float Priority, T Item)>(initialCapacity);
        }

        public int Count => _data.Count;

        public void Enqueue(float priority, T item)
        {
            _data.Add((priority, item));
            SiftUp(_data.Count - 1);
        }

        public (float priority, T item) Dequeue()
        {
            var result = _data[0];
            var lastIndex = _data.Count - 1;
            _data[0] = _data[lastIndex];
            _data.RemoveAt(lastIndex);
            if (_data.Count > 0)
                SiftDown(0);
            return result;
        }

        public void Clear() => _data.Clear();

        private void SiftUp(int i)
        {
            while (i > 0)
            {
                var parent = (i - 1) / 2;
                if (_data[i].Priority >= _data[parent].Priority) break;
                (_data[i], _data[parent]) = (_data[parent], _data[i]);
                i = parent;
            }
        }

        private void SiftDown(int i)
        {
            var count = _data.Count;
            while (true)
            {
                var min = i;
                var left = 2 * i + 1;
                var right = 2 * i + 2;
                if (left < count && _data[left].Priority < _data[min].Priority) min = left;
                if (right < count && _data[right].Priority < _data[min].Priority) min = right;
                if (min == i) break;
                (_data[i], _data[min]) = (_data[min], _data[i]);
                i = min;
            }
        }
    }
}