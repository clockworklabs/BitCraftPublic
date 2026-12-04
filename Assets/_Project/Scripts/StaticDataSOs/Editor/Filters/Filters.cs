#if ODIN_INSPECTOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Sirenix.Utilities;
using UnityEditor;
using UnityEngine;

namespace BitCraft.StaticData
{
    public static class Filters
    {
        private static List<StaticDataFilter> _allFilters = TypeCache.GetTypesDerivedFrom<StaticDataFilter>()
            .Where(t => !t.IsAbstract && !t.IsInterface)
            .Select(t => Activator.CreateInstance(t) as StaticDataFilter)
            .Where(f => f != null)
            .OrderBy(f => f.Priority)
            .ToList();

        /// <summary>
        /// Use this to narrow down a list of entries according to the value of a particular member of each entry.
        /// </summary>
        public static IEnumerable<T> FilterByMember<T>(IEnumerable<T> entries, MemberInfo member, string searchTerm)
        {
            var searchType = member.GetReturnType();
            var filter = GetBestFilter(searchType);

            if (filter == null)
            {
                Debug.LogError($"Couldn't find a filter for type {searchType.Name}. This shouldn't be possible!");
                return null;
            }

            var isMatchMethod = filter.GetType()
                .GetMethod("IsMatch", BindingFlags.Public | BindingFlags.Instance);

            return entries.Where(e =>
            {
                var val = member.GetMemberValue(e);
                var parameters = new[] { val, searchTerm };
                return (bool)(isMatchMethod?.Invoke(filter, parameters) ?? false);
            });
        }

        /// <summary>
        /// Narrows down a IEnumerable according to the value of each element using a .Where() call.
        /// </summary>
        public static IEnumerable<T> FilterValues<T>(IEnumerable<T> values, string searchTerm)
        {
            var searchType = typeof(T);
            var filter = GetBestFilter(searchType);

            if (filter == null)
            {
                Debug.LogError($"Couldn't find a filter for type {searchType.Name}. This shouldn't be possible!");
                return null;
            }

            var isMatchMethod = filter.GetType()
                .GetMethod("IsMatch", BindingFlags.Public | BindingFlags.Instance);

            return values.Where(val =>
            {
                var parameters = new object[] { val, searchTerm };
                return (bool)(isMatchMethod?.Invoke(filter, parameters) ?? false);
            });
        }

        public static StaticDataFilter GetBestFilter(Type type)
        {
            return _allFilters.FirstOrDefault(f =>
            {
                var handledType = f.GetType().BaseType?.GetGenericArguments()[0];
                return handledType?.IsAssignableFrom(type) ?? false;
            });
        }
    }
}
#endif