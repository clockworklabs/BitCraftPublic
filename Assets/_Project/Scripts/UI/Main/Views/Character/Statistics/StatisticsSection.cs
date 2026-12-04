using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal
    {
        public partial class StatisticsSection : RishElement<StatisticsSectionProps>
        {
            protected override Element Render()
            {
                var groupsWidth = Length.Percent(100f / Props.columnsCount);

                var children = new Children();
                for (int i = 0, n = Props.groups.Count; i < n; i += Props.columnsCount)
                {
                    var rowElements = new Children();
                    for (int j = i, m = Mathf.Min(n, i + Props.columnsCount); j < m; j++)
                    {
                        var groupDetails = Props.groups[j];
                        rowElements.Add(StatisticsGroup.Create(
                            entityId: Props.entityId,
                            title: groupDetails.title,
                            width: groupsWidth,
                            stats: groupDetails.stats));
                    }

                    children.Add(HStack.Create(gap: 2, children: rowElements));
                }

                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H3.Create(
                            className: new ClassName
                            {
                                "themed",
                                "text-sand"
                            },
                            text: Props.title),
                        VStack.Create(gap: 2, children: children)
                    });
            }
        }

        [RishValueType]
        public struct StatDefinition
        {
            public RishString icon;
            public RishString title;
            public StatFormat format;
            public RishList<CharacterStatType> stats;
            public CombinedStat.Operation operation;

            public bool isValid => stats.Count > 0;
            public bool isBasic => stats.Count == 1 && icon.IsEmpty && title.IsEmpty && format == StatFormat.Unformatted;

            [RequiresManagedContext]
            public static StatDefinition From(CharacterStatType stat, StatFormat format = default) => new() { stats = stat, format = format };
        }

        [RishValueType]
        public struct StatisticsGroupDetails
        {
            public RishString title;
            public RishList<StatDefinition> stats;
        }

        [RishValueType]
        public struct StatisticsSectionProps
        {
            public ulong entityId;
            public RishString title;
            public int columnsCount;
            public RishList<StatisticsGroupDetails> groups;
        }
    }
}