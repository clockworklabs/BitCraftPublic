using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class SearchAndFilter : RishElement<SearchAndFilterProps, SearchAndFilterState>
        {
            protected override Element Render()
            {
                return VStack.Create(
                    gap: 2,
                    className: "questlog-filter-panel",
                    children: new Children
                    {
                        TextInput.Create(
                            context: UIContext.Modal,
                            updateOnEveryKeystroke: true,
                            displayValue: "Search quests",
                            displayValueIsPlaceholder: true,
                            value: Props.searchFilter,
                            onChange: Sappy.OnSearchFilterChanged),
                        FlexibleRTL.Create(context: UIContext.Modal),
                        Categories.Create(onGroupSelected: Sappy.OnGroupSelected, groupData: Props.groupData)
                    }
                );
            }

            [SapTarget]
            private void OnSearchFilterChanged(string val)
            {
                Props.onSearchFieldChanged?.Invoke(val);
            }

            [SapTarget]
            private void OnGroupSelected(RishString groupName)
            {
                SetGroupFilter(groupName);
                Props.onGroupSelected?.Invoke(groupName);
            }
        }

        [RishValueType]
        public struct SearchAndFilterProps
        {
            public RishString searchFilter;
            public RishList<GroupData> groupData;

            [IgnoreComparison]
            public Action<RishString> onGroupSelected;

            [IgnoreComparison]
            public Action<RishString> onSearchFieldChanged;
        }

        [RishValueType]
        public struct SearchAndFilterState
        {
            public RishString groupFilter;
        }
    }
}