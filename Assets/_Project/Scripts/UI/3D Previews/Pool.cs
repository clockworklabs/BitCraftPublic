using System.Collections.Generic;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class Previews
    {
        public class Pool<T> where T : Preview
        {
            private T Prefab { get; }
            private Transform Parent { get; }
            private Vector3 Origin { get; }
            private float Spacing { get; }
            
            public int NextId { get; set; }

            private Dictionary<int, int> Counts { get; } = new();
            private Dictionary<int, T> Previews { get; } = new();
            private Stack<T> Stack { get; } = new();
            
            private Dictionary<ulong, int> UniqueIds { get; } = new();
            private Dictionary<int, ulong> UniqueKeys { get; } = new();

            public Pool(T prefab, Transform parent, Vector3 origin, float spacing)
            {
                Prefab = prefab;
                Parent = parent;
                Origin = origin;
                Spacing = spacing;
            }
            
            public (int, T) Get(ulong key, bool reusable = true)
            {
                int id;
                T preview;
                if (reusable)
                {
                    id = UniqueIds.GetValueOrDefault(key, -1);
                    preview = Previews.GetValueOrDefault(id);
                }
                else
                {
                    id = -1;
                    preview = null;
                }

                if (id < 0)
                {
                    id = NextId++;
                }

                if (reusable)
                {
                    UniqueIds[key] = id;
                    UniqueKeys[id] = key;
                }

                Counts[id] = Counts.GetValueOrDefault(id, 0) + 1;

                if(preview == null && !Stack.TryPop(out preview))
                {
                    preview = Instantiate(Prefab, Parent.position + Origin + Vector3.right * (Previews.Count + Stack.Count) * Spacing, Quaternion.identity, Parent);
                }
                
                Previews[id] = preview;
            
                return (id, preview);
            }
            public void DropInterest(int id)
            {
                if (!Counts.TryGetValue(id, out var count)) return;
                if (count <= 1)
                {
                    Counts.Remove(id);
                    if (UniqueKeys.TryGetValue(id, out var key))
                    {
                        UniqueIds.Remove(key);
                        UniqueKeys.Remove(id);
                    }
                    
                    if (Previews.TryGetValue(id, out var preview))
                    {
                        preview.gameObject.SetActive(false);
                        Previews.Remove(id);
                        Stack.Push(preview);
                    }
                }
                else
                {
                    Counts[id] = count - 1;
                }
            }
        }
    }
}