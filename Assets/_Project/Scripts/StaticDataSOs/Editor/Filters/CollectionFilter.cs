#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace BitCraft.StaticData
{
    public class CollectionFilter : StaticDataFilter<ICollection>
    {
        protected override string[] Hints => null;
        public override int Priority => 1000;

        // Returns true if any element's filter passes.
        public override bool IsMatch(ICollection obj, string searchTerm)
        {
            var collectionType = obj.GetType().GetGenericArguments()[0];
            var filterMethod = typeof(Filters).GetMethod(nameof(Filters.FilterValues), BindingFlags.Public | BindingFlags.Static)?
                .MakeGenericMethod(collectionType);
            var filteredList = filterMethod?.Invoke(null, new object[] { obj, searchTerm }) as IEnumerable;

            if (filteredList == null)
            {
                Debug.LogError($"CollectionFilter cannot process object of type {obj.GetType().Name}");
                return false;
            }

            return filteredList.GetEnumerator().MoveNext();
        }

        public override string[] GetHints(Type memberType)
        {
            var hintList = new List<string>();

            var collectionType = memberType?.GetGenericArguments()[0];
            var filter = Filters.GetBestFilter(collectionType);
            hintList.Add($"=== {collectionType?.Name} ===");
            hintList.AddRange(filter.GetHints(collectionType));

            return hintList.ToArray();
        }
    }
}
#endif