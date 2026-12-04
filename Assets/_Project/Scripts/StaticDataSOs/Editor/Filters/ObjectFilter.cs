using System;

namespace BitCraft.StaticData
{
    public class ObjectFilter : StaticDataFilter<object>
    {
        protected override string[] Hints =>
            new[] { "Matches by name using the object's ToString() method. Might be inaccurate depending on the column type." };
        public override int Priority => int.MaxValue;

        public override bool IsMatch(object obj, string searchTerm)
        {
            if (obj == null) return false;
            return obj.ToString().Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase);
        }
    }
}