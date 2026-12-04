#if ODIN_INSPECTOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NSubstitute.Core;
using Sirenix.OdinInspector;
using Sirenix.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.Serialization;

namespace BitCraft.StaticData
{
    public partial class TableInspector<TObj, TSats>
    {
        [Serializable]
        private struct Filter
        {
            [HorizontalGroup(width: 15), HideLabel]
            public bool enabled;

            [HorizontalGroup(width: 150), PureLabel, EnableGUI]
            public string filterName;

            [HorizontalGroup, HideLabel, DelayedProperty, OnValueChanged(nameof(InputFieldChanged))]
            public string input;

            [HorizontalGroup(width: 35), PureLabel, EnableGUI]
            public string orderLabel;

            [HorizontalGroup(width: 15), HideLabel, OnValueChanged("@OrderChangeCallback?.Invoke()")]
            public bool order1, order2, order3;

            public MemberInfo MemberInfo { get; set; }
            public Action OrderChangeCallback { get; set; }
            public int FilterAttributeOrder { get; set; }

            private void InputFieldChanged()
            {
                if (!string.IsNullOrEmpty(input))
                {
                    enabled = true;
                }
            }
        }

        [ShowInInspector, OnValueChanged(nameof(RefreshView), true), ListDrawerSettings(IsReadOnly = true)]
        [LabelText("Filters and Ordering"), ListElementInlineButton(nameof(GetFilterHints), "", SdfIconType.Question)]
        private List<Filter> filters;

        private static Dictionary<Type, List<Filter>> _lastKnownFilters = new();

        private void SetupFilters()
        {
            if (_lastKnownFilters.TryGetValue(typeof(TObj), out var oldFilters))
            {
                filters = oldFilters;
                return;
            }

            filters = typeof(TObj).GetMembers().Where(m => m.GetCustomAttribute<StaticDataFilterable>() != null)
                .Select((m, index) => new Filter()
                {
                    enabled = false,
                    filterName = ObjectNames.NicifyVariableName(m.Name),
                    input = "",
                    MemberInfo = m,
                    orderLabel = "Order",
                    OrderChangeCallback = () => OnOrderingChanged(index),
                    FilterAttributeOrder = m.GetCustomAttribute<StaticDataFilterable>().Order
                })
                .OrderBy(f => f.FilterAttributeOrder)
                .ToList();
        }

        private void OnOrderingChanged(int index)
        {
            for (int i = 0; i < filters.Count; i++)
            {
                if (i == index)
                {
                    continue;
                }

                var filter = filters[i];
                filter.order1 = !filters[index].order1 && filters[i].order1;
                filter.order2 = !filters[index].order2 && filters[i].order2;
                filter.order3 = !filters[index].order3 && filters[i].order3;
                filters[i] = filter;
            }
        }

        private IEnumerable<TObj> ApplyFiltersAndOrdering(IEnumerable<TObj> query)
        {
            _lastKnownFilters[typeof(TObj)] = filters;

            if (filters == null)
            {
                return query;
            }

            foreach (var filter in filters)
            {
                if (!filter.enabled)
                {
                    continue;
                }

                query = Filters.FilterByMember(query, filter.MemberInfo, filter.input);
            }

            List<Filter> orderers = new();
            orderers.Add(filters.FirstOrDefault(f => f.order1));
            orderers.Add(filters.FirstOrDefault(f => f.order2));
            orderers.Add(filters.FirstOrDefault(f => f.order3));

            IOrderedEnumerable<TObj> orderedQuery = null;
            foreach (var orderer in orderers)
            {
                if (!orderer.Equals(default(Filter)))
                {
                    orderedQuery = orderedQuery == null ?
                        query.OrderBy(obj => orderer.MemberInfo.GetMemberValue(obj), SafeComparer.Instance) :
                        orderedQuery.ThenBy(obj => orderer.MemberInfo.GetMemberValue(obj), SafeComparer.Instance);
                }
            }

            return orderedQuery ?? query;
        }

        private void GetFilterHints(Filter element)
        {
            var memberType = element.MemberInfo.GetReturnType();
            var filter = Filters.GetBestFilter(element.MemberInfo.GetReturnType());
            var hints = filter.GetHints(memberType);

            EditorUtility.DisplayDialog("Filter Hints", $"Filter hints for {memberType.Name}.\n" +
                                                        $"Using filter {filter.GetType().Name}:\n" +
                                                        $"==============\n\n" +
                                                        $"{string.Join('\n', hints)}", "Close");
        }

        /// <summary>
        /// Compares objects if they are IComparable. If not, compare them via their ToString() instead.
        /// </summary>
        private class SafeComparer : IComparer<object>
        {
            public static readonly SafeComparer Instance = new();
            private SafeComparer() { }
            public int Compare(object x, object y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x is null) return -1;
                if (y is null) return 1;

                // If both are comparable and compatible types
                if (x is IComparable comparable && x.GetType() == y.GetType())
                {
                    return comparable.CompareTo(y);
                }

                // Fallback to string comparison
                return string.Compare(x.ToString(), y.ToString(), StringComparison.Ordinal);
            }
        }
    }
}
#endif