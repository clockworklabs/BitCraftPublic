using RishUI;
using UnityEngine.UIElements;

namespace BitCraft.UI.Randy
{
    public partial class CharacterModal {
        public partial class StatisticsGroup : RishElement<StatisticsGroupProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                foreach (var def in Props.stats)
                {
                    if (!def.isValid) continue;

                    children.Add(def.isBasic
                        ? BasicStat.Create(entityId: Props.entityId, stat: def.stats[0])
                        : CombinedStat.Create(
                            entityId: Props.entityId,
                            stats: def.stats,
                            icon: def.icon,
                            title: def.title,
                            format: def.format,
                            operation: def.operation));
                }

                return Square.Create(
                    className: new ClassName
                    {
                        "themed",
                        "tint-wine--20"
                    },
                    style: new Style
                    {
                        width = Props.width,
                        maxWidth = Props.width
                    },
                    radius: 2,
                    outline: true,
                    children: VStack.Create(
                        className: "m-3",
                        gap: 3,
                        children: new Children
                        {
                            H5.Create(text: Props.title),
                            VStack.Create(
                                gap: 2,
                                children: children)
                        }));
            }
        }

        [RishValueType]
        public struct StatisticsGroupProps
        {
            public ulong entityId;
            public RishString title;
            public Length width;
            public RishList<StatDefinition> stats;
        }
    }
}