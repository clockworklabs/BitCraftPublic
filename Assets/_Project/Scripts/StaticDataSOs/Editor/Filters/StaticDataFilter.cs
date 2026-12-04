using System;

namespace BitCraft.StaticData
{
    public abstract class StaticDataFilter
    {
        protected abstract string[] Hints { get; }
        public virtual int Priority => 0;
        public virtual string[] GetHints(Type memberType) => Hints;
    }

    public abstract class StaticDataFilter<T> : StaticDataFilter
    {
        public abstract bool IsMatch(T obj, string searchTerm);
    }
}