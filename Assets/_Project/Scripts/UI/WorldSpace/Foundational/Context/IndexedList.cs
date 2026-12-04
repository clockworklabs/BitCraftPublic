using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public class IndexedList<TKey, TValue> where TKey : unmanaged
    {
        private List<TValue> List { get; } = new();
        private Dictionary<TKey, int> Indices { get; } = new();
        private Dictionary<int, TKey> Keys { get; } = new();

        public int Count => List.Count;

        public TValue this[int index] => List[index];
        public TValue this[TKey key]
        {
            get => List[Indices[key]];
            set
            {
                if (Indices.TryGetValue(key, out var index))
                {
                    List[index] = value;
                }
                else
                {
                    Add(key, value);
                }
            }
        }

        public void Clear()
        {
            List.Clear();
            Indices.Clear();
            Keys.Clear();
        }

        public void Add(TKey key, TValue value)
        {
            if (Indices.ContainsKey(key))
            {
                throw new UnityException($"IndexedList already contains {value}");
            }

            var index = List.Count;
            Indices.Add(key, index);
            Keys.Add(index, key);
            List.Add(value);
        }

        public bool Remove(TKey key) => Remove(key, out _);
        public bool Remove(TKey key, out TValue value)
        {
            if (Indices.TryGetValue(key, out var index))
            {
                value = List[index];
                return RemoveAtSwapBack(index);
            }

            value = default;
            return false;
        }

        public bool RemoveAtSwapBack(int index)
        {
            if (index < 0 || index >= Count)
            {
                return false;
            }

            var key = Keys[index];
            var lastIndex = Count - 1;
            if (index < lastIndex)
            {
                var lastKey = Keys[lastIndex];

                Indices[lastKey] = index;
                Keys[index] = lastKey;
            }

            Indices.Remove(key);
            Keys.Remove(lastIndex);
            List.RemoveAtSwapBack(index);

            return true;
        }

        public bool TryGetValue(TKey key, out TValue value)
        {
            if (Indices.TryGetValue(key, out var index))
            {
                value = List[index];
                return true;
            }

            value = default;
            return false;
        }
    }
}