using System;

namespace BitCraft.StaticData
{
    public class StaticDataFilterable : Attribute
    {
        public int Order { get; }

        public StaticDataFilterable(int order = 0)
        {
            Order = order;
        }
    }
}