using System;
using System.Collections.Generic;
using UnityEngine;

public class ResourcePool<T>
{
    private readonly Func<T> _generator;

    private readonly Stack<T> _stack = new Stack<T>();
    public int Count => _stack.Count;

    public ResourcePool(Func<T> generator)
    {
        _generator = generator;
    }

    public T Get()
    {
        if (_stack.Count > 0)
        {
            var temp = _stack.Pop();
            return temp;
        }

        return _generator();
    }

    public void Add(T item)
    {
        _stack.Push(item);
    }
}

public class KeyedResourcePool<T>
{
    private readonly Dictionary<int, ResourcePool<T>> _poolsIndex = new Dictionary<int, ResourcePool<T>>();

    public T Get(int key, Func<T> generator)
    {
        ResourcePool<T> pool;
        _poolsIndex.TryGetValue(key, out pool);
        if (pool == null)
        {
            pool = new ResourcePool<T>(generator);
            _poolsIndex[key] = pool;
        }

        return pool.Get();
    }

    public void Add(int key, T item)
    {
        ResourcePool<T> pool;
        _poolsIndex.TryGetValue(key, out pool);
        if (pool == null)
        {
            Debug.LogError("You must get a resource by a key before adding one of that key.");
            return;
        }

        pool.Add(item);
    }
}