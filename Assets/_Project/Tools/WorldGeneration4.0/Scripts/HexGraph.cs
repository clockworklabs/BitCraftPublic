using System;
using System.Collections.Generic;
using UnityEngine;
using BitCraft.Spacetime;
using System.Linq;

namespace BitCraft.WorldGeneration_4_0
{
    public abstract class IHexNode
    {
        private HexCoordinates? _coordinates;
        public HexCoordinates Coordinates => _coordinates.Value;

        public void SetCoordinates(HexCoordinates coordinates)
        {
            if (_coordinates.HasValue)
            {
                return;
            }

            _coordinates = coordinates;
        }
    }

    public class HexGraph<T> where T : IHexNode, new()
    {
        public int Width { get; }
        public int Depth { get; }

        private T[] Nodes { get; }

        public int Count => Nodes.Length;

        public HexGraph(int width, int depth)
        {
            Width = width;
            Depth = depth;

            Nodes = new T[width * depth];

            for (var i = 0; i < width; i++)
            {
                for (var j = 0; j < depth; j++)
                {
                    var index = GetIndex(i, j);
                    var node = new T();
                    node.SetCoordinates(HexCoordinates.FromOffsetCoordinates(i, j, Dimensions.OVERWORLD));
                    Nodes[index] = node;
                }
            }
        }

        public T Get(int index) => index >= 0 && index < Nodes.Length ? Nodes[index] : null;

        private int GetIndex(T node) => GetIndex(node.Coordinates);
        public int GetIndex(HexCoordinates coordinates) => GetIndex(coordinates.ToOffsetCoordinates());
        public int GetIndex(OffsetCoordinates coordinates) => GetIndex(coordinates.X, coordinates.Z);

        public int GetIndex(int x, int z)
        {
            if (x < 0 || x >= Width || z < 0 || z >= Depth)
            {
                return -1;
            }

            return z * Width + x;
        }

        public int[] Sort(Comparison<T> comparison) => Sort(comparison, Count);

        public int[] Sort(Comparison<T> comparison, int count)
        {
            var indices = new List<int>(Count);
            for (int i = 0, n = Count; i < n; i++)
            {
                indices.Add(i);
            }

            indices.Sort((x, y) => comparison(Nodes[x], Nodes[y]));

            var array = new int[count];
            indices.CopyTo(0, array, 0, count);

            return array;
        }

        public bool AreNeighbors(T a, T b) => AreNeighbors(GetIndex(a), GetIndex(b));

        public bool AreNeighbors(int a, int b)
        {
            for (var i = 0; i < 6; i++)
            {
                if (b == GetNeighbour(a, i))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetNeighbour(int index, int neighbourIndex)
        {
            if (neighbourIndex < 0 || neighbourIndex >= 6)
            {
                return -1;
            }

            var node = Nodes[index];
            var coordinates = node.Coordinates;

            HexCoordinates neighborCoordinates;
            switch (neighbourIndex)
            {
                case 0:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.Ne);
                    break;
                case 1:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.Nw);
                    break;
                case 2:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.W);
                    break;
                case 3:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.Sw);
                    break;
                case 4:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.Se);
                    break;
                case 5:
                    neighborCoordinates = coordinates.Neighbor(HexDirection.E);
                    break;
                default:
                    return -1;
            }

            var offset = neighborCoordinates.ToOffsetCoordinates();

            return GetIndex(offset.X, offset.Z);
        }

        public IEnumerable<int> GetNeighbours(int index)
        {
            for (int i = 0; i < 6; i++)
            {
                yield return GetNeighbour(index, i);
            }
        }

        public void FloodFill(int origin, Predicate<T> predicate, Action<T> f)
        {
            var added = new HashSet<int>();
            var pending = new Queue<int>(Nodes.Length);

            pending.Enqueue(origin);
            added.Add(origin);

            while (pending.Count > 0)
            {
                var nodeIndex = pending.Dequeue();

                var node = Nodes[nodeIndex];
                if (!predicate(node))
                {
                    continue;
                }

                f.Invoke(node);
                for (var i = 0; i < 6; i++)
                {
                    var neighborIndex = GetNeighbour(nodeIndex, i);
                    if (neighborIndex < 0 || added.Contains(neighborIndex))
                    {
                        continue;
                    }

                    added.Add(neighborIndex);
                    pending.Enqueue(neighborIndex);
                }
            }
        }

        public void DistanceTo(Predicate<T> target, Func<T, int> getter, Action<T, int> setter)
        {
            var pending = new Queue<int>();
            var added = new HashSet<int>();

            for (int i = 0, n = Nodes.Length; i < n; i++)
            {
                var node = Nodes[i];

                if (target(node))
                {
                    setter(node, 0);

                    for (var j = 0; j < 6; j++)
                    {
                        var neighborIndex = GetNeighbour(i, j);
                        if (neighborIndex < 0 || added.Contains(neighborIndex))
                        {
                            continue;
                        }

                        var neighbor = Nodes[neighborIndex];

                        if (target(neighbor))
                        {
                            continue;
                        }

                        added.Add(neighborIndex);
                        pending.Enqueue(neighborIndex);
                    }
                }
                else
                {
                    setter(node, -1);
                }
            }

            while (pending.Count > 0)
            {
                var nodeIndex = pending.Dequeue();
                var node = Nodes[nodeIndex];

                var min = int.MaxValue;
                for (var i = 0; i < 6; i++)
                {
                    var neighborIndex = GetNeighbour(nodeIndex, i);
                    if (neighborIndex < 0)
                    {
                        continue;
                    }

                    var neighbor = Nodes[neighborIndex];

                    var distance = getter(neighbor);
                    if (distance >= 0)
                    {
                        if (distance < min)
                        {
                            min = distance;
                        }
                    }
                    else if (!added.Contains(neighborIndex))
                    {
                        added.Add(neighborIndex);
                        pending.Enqueue(neighborIndex);
                    }
                }

                setter(node, min + 1);
            }
        }


        public void BreadthFirst(Predicate<T> start, Action<T> setup, Action<T, int> weight, Predicate<T> ignore = null)
        {
            var pending = new Queue<int>();
            var added = new HashSet<int>();

            for (int i = 0, n = Nodes.Length; i < n; i++)
            {
                var node = Nodes[i];

                if (!start(node))
                {
                    continue;
                }

                setup?.Invoke(node);
                added.Add(i);

                for (var j = 0; j < 6; j++)
                {
                    var neighborIndex = GetNeighbour(i, j);
                    if (neighborIndex < 0)
                    {
                        continue;
                    }

                    var neighbor = Nodes[neighborIndex];

                    if (!start(neighbor))
                    {
                        AddToQueue(neighborIndex);
                    }
                }
            }

            while (pending.Count > 0)
            {
                var nodeIndex = pending.Dequeue();
                var node = Nodes[nodeIndex];

                weight(node, nodeIndex);

                if (ignore != null && ignore(node))
                {
                    continue;
                }

                for (var i = 0; i < 6; i++)
                {
                    var neighborIndex = GetNeighbour(nodeIndex, i);
                    if (neighborIndex < 0)
                    {
                        continue;
                    }

                    AddToQueue(neighborIndex);
                }
            }

            void AddToQueue(int index)
            {
                if (added.Contains(index))
                {
                    return;
                }

                added.Add(index);
                pending.Enqueue(index);
            }
        }

        public void Smooth(
            Predicate<T> start,
            Func<T, int> getter,
            Action<T, int> setter,
            float t = 0.5f,
            int times = 1,
            Predicate<T> ignore = null
        )
        {
            for (var i = 0; i < times; i++)
            {
                BreadthFirst(start, null, (node, index) =>
                {
                    var count = 0;
                    float average = 0;
                    for (var j = 0; j < 6; j++)
                    {
                        var neighborIndex = GetNeighbour(index, j);
                        if (neighborIndex < 0)
                        {
                            continue;
                        }

                        var neighbor = Get(neighborIndex);
                        count++;
                        average += getter(neighbor);
                    }

                    average /= count;

                    setter(node, (int)Mathf.Lerp(getter(node), average, t));
                }, ignore);
            }
        }

        /// <summary>
        /// Find all areas that satisfy `predicate` and flood-fill each one with a LOCAL minimum value
        /// </summary>
        /// <param name="predicate"></param>
        /// <param name="getter"></param>
        /// <param name="setter"></param>
        public void MinFloodFillAllAreas(Predicate<T> predicate, Func<T, int> getter, Action<T, int> setter)
        {
            HashSet<int> filteredNodes = new HashSet<int>(Nodes.Length / 2);
            for (int index = 0; index < Nodes.Length; index++)
            {
                if (!predicate(Nodes[index]))
                {
                    continue;
                }
                filteredNodes.Add(index);
            }

            List<int> contiguousArea = new List<int>(filteredNodes.Count / 2);
            Queue<int> open = new Queue<int>(filteredNodes.Count / 2);
            while (filteredNodes.Count > 0)
            {
                contiguousArea.Clear();

                int index = filteredNodes.First();
                filteredNodes.Remove(index);
                contiguousArea.Add(index);
                open.Enqueue(index);

                int min = getter(Nodes[index]);
                while (open.Count > 0)
                {
                    index = open.Dequeue();
                    foreach (var neighbor in GetNeighbours(index))
                    {
                        if (filteredNodes.Contains(neighbor))
                        {
                            filteredNodes.Remove(neighbor);
                            open.Enqueue(neighbor);
                            contiguousArea.Add(neighbor);
                            min = Mathf.Min(min, getter(Nodes[neighbor]));
                        }
                    }
                }

                for (int i = 0; i < contiguousArea.Count; i++)
                {
                    setter(Nodes[contiguousArea[i]], min);
                }
            }
        }

        /// <summary>
        /// Find all areas that satisfy `predicate` and flood-fill each one with a LOCAL maximum value
        /// </summary>
        /// <param name="predicate"></param>
        /// <param name="getter"></param>
        /// <param name="setter"></param>
        public void MaxFloodFillAllAreas(Predicate<T> predicate, Func<T, int> getter, Action<T, int> setter)
        {
            HashSet<int> filteredNodes = new HashSet<int>(Nodes.Length / 2);
            for (int index = 0; index < Nodes.Length; index++)
            {
                if (!predicate(Nodes[index]))
                {
                    continue;
                }
                filteredNodes.Add(index);
            }

            List<int> contiguousArea = new List<int>(filteredNodes.Count / 2);
            Queue<int> open = new Queue<int>(filteredNodes.Count / 2);
            while (filteredNodes.Count > 0)
            {
                contiguousArea.Clear();

                int index = filteredNodes.First();
                filteredNodes.Remove(index);
                contiguousArea.Add(index);
                open.Enqueue(index);

                int max = getter(Nodes[index]);
                while (open.Count > 0)
                {
                    index = open.Dequeue();
                    foreach (var neighbor in GetNeighbours(index))
                    {
                        if (filteredNodes.Contains(neighbor))
                        {
                            filteredNodes.Remove(neighbor);
                            open.Enqueue(neighbor);
                            contiguousArea.Add(neighbor);
                            max = Mathf.Max(max, getter(Nodes[neighbor]));
                        }
                    }
                }

                for (int i = 0; i < contiguousArea.Count; i++)
                {
                    setter(Nodes[contiguousArea[i]], max);
                }
            }
        }
    }
}