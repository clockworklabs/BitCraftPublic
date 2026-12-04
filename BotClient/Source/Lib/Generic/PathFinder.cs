using C5;
using BitCraft;

public static class PathFinder
{
    private static IntervalHeap<Node> OpenQueue = new IntervalHeap<Node>(512, new NodeFScoreComparer());
    private static Dictionary<HexCoordinates, Node> OpenDict = new Dictionary<HexCoordinates, Node>(512);
    private static Dictionary<HexCoordinates, Node> ClosedDict = new Dictionary<HexCoordinates, Node>(512);


    public static List<HexCoordinates> PathToNode(Node targetNode)
    {
        var list = new List<HexCoordinates>(32);
        list.Add(targetNode.Cell);
        Node parent;
        while (ClosedDict.TryGetValue(targetNode.ParentCoord, out parent))
        {
            list.Add(parent.Cell);
            targetNode = parent;
        }

        list.Reverse();
        return list;
    }

    public static List<HexCoordinates> ShortestPathToTarget(
        HexCoordinates source,
        HexCoordinates target,
        Func<HexCoordinates, HexCoordinates, float> distanceFunc,
        Func<HexCoordinates, IEnumerable<Edge>> edges,
        Func<HexCoordinates, bool> shouldContinue,
        int maxNodes = -1,
        bool returnPathToClosestNode = true
    )
    {
        var nodes = Walk(source, node => distanceFunc(node, target), edges, shouldContinue, maxNodes);
        var targetNode = new Node(distanceFunc(source, target), source);
        if (!nodes.ContainsKey(target))
        {
            if (returnPathToClosestNode)
            {
                var minGScore = float.MaxValue;
                foreach (var node in nodes.Values)
                {
                    var equal = Util.Approximately(node.HScore, targetNode.HScore);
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

        return PathToNode(targetNode);
    }

    public static Dictionary<HexCoordinates, Node> Walk(
        HexCoordinates source,
        Func<HexCoordinates, float> hScoreF,
        Func<HexCoordinates, IEnumerable<Edge>> edges,
        Func<HexCoordinates, bool> shouldContinue,
        int maxNodes
    )
    {
        OpenDict.Clear();
        ClosedDict.Clear();
        while (OpenQueue.Count > 0)
        {
            OpenQueue.DeleteMin();
        }

        var visited = 0;
        var hScore = hScoreF(source);
        var sourceNode = new Node(hScore, source);
        sourceNode.GScore = 0;

        if (!shouldContinue(source))
        {
            ClosedDict[source] = sourceNode;
            return ClosedDict;
        }

        OpenQueue.Add(ref sourceNode.Handle, sourceNode);
        OpenDict.Add(source, sourceNode);

        while (!OpenQueue.IsEmpty)
        {
            if (maxNodes > 0 && visited > maxNodes)
            {
                return ClosedDict;
            }

            var current = OpenQueue.DeleteMin();

            ++visited;
            ClosedDict.Add(current.Cell, current);
            if (!shouldContinue(current.Cell))
            {
                break;
            }

            foreach (var edge in edges(current.Cell))
            {
                var neighbor = edge.Value;
                var distance = edge.Distance;
                if (distance < 0)
                {
                    // Negative edge weights not allowed
                    continue;
                }

                if (!OpenDict.ContainsKey(neighbor))
                {
                    var h = hScoreF(neighbor);
                    var neighborNode = new Node(h, neighbor);
                    OpenQueue.Add(ref neighborNode.Handle, neighborNode);
                    OpenDict.Add(neighbor, neighborNode);
                }

                var proposedGScore = current.GScore + distance;
                var oldNode = OpenDict[neighbor];
                var oldGScore = oldNode.GScore;
                if (proposedGScore > oldGScore || Util.Approximately(proposedGScore, oldGScore))
                {
                    // Don't update anything
                    continue;
                }

                var newNode = new Node(oldNode.HScore, oldNode.Cell);
                newNode.Handle = oldNode.Handle;
                newNode.GScore = proposedGScore;
                newNode.ParentCoord = current.Cell;

                OpenQueue.Replace(newNode.Handle, newNode);
                OpenDict[neighbor] = newNode;
            }
        }

        return ClosedDict;
    }

    public struct Edge
    {
        public float Distance;
        public HexCoordinates Value;
    }

    public struct Node
    {
        public HexCoordinates Cell;
        public float GScore;

        public IPriorityQueueHandle<Node> Handle;
        public float HScore;
        public HexCoordinates ParentCoord;

        public Node(float hScore, HexCoordinates cell)
        {
            GScore = int.MaxValue;
            HScore = hScore;
            Cell = cell;
            Handle = null;
            ParentCoord = default;
        }

        public float FScore => GScore + HScore;

        public override int GetHashCode()
        {
            return Cell.GetHashCode();
        }
    }

    private class NodeFScoreComparer : IComparer<Node>
    {
        public int Compare(Node a, Node b)
        {
            if (Util.Approximately(a.FScore, b.FScore))
            {
                return 1;
            }

            return a.FScore - b.FScore < 0 ? -1 : 1;
        }
    }
}

public static class PathFinder<T> where T : IEquatable<T>
{
    public class PathFinderState
    {
        public IntervalHeap<Node> OpenQueue = new IntervalHeap<Node>(1000, new NodeFScoreComparer());
        public Dictionary<T, Node> OpenDict = new Dictionary<T, Node>(1000);
        public Dictionary<T, Node> ClosedDict = new Dictionary<T, Node>(1000);

        public void Reset()
        {
            //while (OpenQueue.Count > 0)
            //{
            //    OpenQueue.DeleteMax();
            //}
            OpenQueue = new IntervalHeap<Node>(1000, new NodeFScoreComparer()); //It's cheaper to re-allocate queue than to clear it one element at a time :/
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
                    var equal = Util.Approximately(node.HScore, targetNode.HScore);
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
            if (Util.Approximately(a.FScore, b.FScore))
            {
                return 1;
            }

            return a.FScore - b.FScore < 0 ? -1 : 1;
        }
    }
}