using System.Collections.Generic;

public static class SetPool<T>
{
    private static readonly Stack<HashSet<T>> stack = new Stack<HashSet<T>>();

    public static HashSet<T> Get()
    {
        if (stack.Count > 0)
        {
            return stack.Pop();
        }

        return new HashSet<T>();
    }

    public static void Add(HashSet<T> set)
    {
        set.Clear();
        stack.Push(set);
    }
}