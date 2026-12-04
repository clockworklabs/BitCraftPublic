using System;
using System.Collections.Generic;
using C5;
using UnityEngine;
using BitCraft.Spacetime;
using BitCraft;

public static class PathFinder<T> where T : IEquatable<T>
{
    public class PathFinderState
    {
        public IntervalHeap<Node> OpenQueue = new IntervalHeap<Node>(1000, new NodeFScoreComparer());
        public Dictionary<T, Node> OpenDict = new Dictionary<T, Node>(1000);
        public Dictionary<T, Node> ClosedDict = new Dictionary<T, Node>(1000);

        public void Reset()
        {
            var c = OpenQueue.Count;
            if (OpenQueue.Count < 30)
            {
                while (OpenQueue.Count > 0)
                {
                    OpenQueue.DeleteMin();
                }
            }
            else //At this point it's cheaper to re-allocate queue than to clear it one element at a time :/
            {
                OpenQueue = new IntervalHeap<Node>(1000, new NodeFScoreComparer());
            }
            OpenDict.Clear();
            ClosedDict.Clear();
        }
    }



    public static List<T> PathToNode(T sourceCoordinates, Node targetNode, PathFinderState state)
    {
        var closedDict = state.ClosedDict;
        var list = new List<T>(32);
        list.Add(targetNode.Coord);
        if (targetNode.Coord.Equals(sourceCoordinates))
        {
            return list;
        }
        Node parent;
        while (closedDict.TryGetValue(targetNode.ParentCoord, out parent))
        {
            list.Add(parent.Coord);

            if (parent.Coord.Equals(sourceCoordinates))
            {
                break;
            }

            targetNode = parent;
            if (list.Count > 10000)
            {
                throw new Exception("PathToNode stuck in infinite loop");//Otherwise it will take a while to run out of memory
            }
        }
        // Debug.Log("MG path count " + list.Count);

        list.Reverse();
        return list;
    }

    public static List<T> ShortestPathToTarget(
        T source,
        T target,
        Func<T, float> hScoreF,
        Func<T, IEnumerable<Edge>> edges,
        Func<T, bool> shouldContinue,
        PathFinderState state,
        int maxNodes = -1,
        bool returnPathToClosestNode = true
    )
    {
        var nodes = Walk(source, hScoreF, edges, shouldContinue, maxNodes, state);
        var targetNode = new Node(hScoreF(source), source);
        if (!nodes.ContainsKey(target))
        {
            if (returnPathToClosestNode)
            {
                var minGScore = float.MaxValue;
                foreach (var node in nodes.Values)
                {
                    var equal = Mathf.Approximately(node.HScore, targetNode.HScore);
                    if (node.HScore < targetNode.HScore || equal)
                    {
                        if (equal)
                        {
                            if (node.GScore < minGScore)
                            {
                                targetNode = node;
                                minGScore = targetNode.GScore;
                            }
                        }
                        else
                        {
                            targetNode = node;
                            minGScore = targetNode.GScore;
                        }
                    }
                }
            }
            else
            {
                return null;
            }
        }
        else
        {
            targetNode = nodes[target];
        }

        return PathToNode(source, targetNode, state);
    }

    public static Dictionary<T, Node> Walk(
        T source,
        Func<T, float> hScoreF,
        Func<T, IEnumerable<Edge>> edges,
        Func<T, bool> shouldContinue,
        int maxNodes,
        PathFinderState state
    )
    {
        if (state == null)
        {
            state = new PathFinderState();
        }
        var openQueue = state.OpenQueue;
        var openDict = state.OpenDict;
        var closedDict = state.ClosedDict;

        if (state == null || (state.OpenDict.Count == 0 && state.ClosedDict.Count == 0))//Start new walk
        {
            openDict.Clear();
            closedDict.Clear();
            while (openQueue.Count > 0)
            {
                openQueue.DeleteMin();
            }

            var hScore = hScoreF(source);
            var sourceNode = new Node(hScore, source);
            sourceNode.GScore = 0;
            sourceNode.ParentCoord = source;

            if (!shouldContinue(source))
            {
                closedDict[source] = sourceNode;
                return closedDict;
            }

            openQueue.Add(ref sourceNode.Handle, sourceNode);
            openDict.Add(source, sourceNode);
        }

        if (maxNodes < 0)
        {
            maxNodes = int.MaxValue;
        }

        var visited = 0;
        while (!openQueue.IsEmpty)
        {
            if (visited > maxNodes)
            {
                return closedDict;
            }

            var current = openQueue.DeleteMin();

            ++visited;
            closedDict.Add(current.Coord, current);

            if (!shouldContinue(current.Coord))
            {
                //Debug.Log("Processed nodes: " + visited);
                break;
            }

            foreach (var edge in edges(current.Coord))
            {
                var neighbor = edge.Value;
                var distance = edge.Distance;
                if (distance < 0)
                {
                    // Negative edge weights not allowed
                    continue;
                }

                var proposedGScore = current.GScore + distance;
                if (!openDict.ContainsKey(neighbor))
                {
                    var h = hScoreF(neighbor);
                    var neighborNode = new Node(h, neighbor);
                    neighborNode.GScore = proposedGScore;
                    neighborNode.FScore = neighborNode.GScore + neighborNode.HScore;
                    neighborNode.ParentCoord = current.Coord;
                    openQueue.Add(ref neighborNode.Handle, neighborNode);
                    openDict.Add(neighbor, neighborNode);
                    continue;
                }

                var oldNode = openDict[neighbor];
                var oldGScore = oldNode.GScore;
                if (proposedGScore >= oldGScore - 0.000001f)
                {
                    // Don't update anything
                    continue;
                }

                var newNode = new Node(oldNode.HScore, oldNode.Coord);
                newNode.Handle = oldNode.Handle;
                newNode.GScore = proposedGScore;
                newNode.FScore = newNode.GScore + newNode.HScore;
                newNode.ParentCoord = current.Coord;

                if (!closedDict.ContainsKey(newNode.Coord))
                {
                    openQueue.Replace(newNode.Handle, newNode);
                }
                else
                {
                    closedDict[newNode.Coord] = newNode;
                }
                openDict[neighbor] = newNode;
            }
        }

        return closedDict;
    }

    public struct Edge
    {
        public float Distance;
        public T Value;
    }

    public struct Node
    {
        public T Coord;
        public float GScore;

        public IPriorityQueueHandle<Node> Handle;
        public float HScore;
        public T ParentCoord;
        public float FScore;

        public Node(float hScore, T cell)
        {
            GScore = int.MaxValue;
            HScore = hScore;
            FScore = hScore;
            Coord = cell;
            Handle = null;
            ParentCoord = default;
        }

        public override int GetHashCode()
        {
            // IMPORTANT!!!
            // If the generic type T is a value type (i.e. struct) which doesn't override
            // GetHashCode() this function will allocate by boxing the value type.
            return Coord.GetHashCode();
        }

        public override string ToString()
        {
            return Coord.ToString();
        }
    }

    private class NodeFScoreComparer : IComparer<Node>
    {
        public int Compare(Node a, Node b)
        {
            if (Mathf.Approximately(a.FScore, b.FScore))
            {
                return 1;
            }

            return a.FScore - b.FScore < 0 ? -1 : 1;
        }
    }
}