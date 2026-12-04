using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityStats : RishElement<EntityStatsProps>
        {
            protected override Element Render()
            {
                return HStack.Create(
                    className: "compendium-entity-stats",
                    gap: 2,
                    children: new Children
                    {
                        Square.Create(
                            radius: 2,
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "themed",
                                "tint-sand--1"
                            },
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "justify-content-center",
                                    "p-2"
                                },
                                gap: 1,
                                children: new Children
                                {
                                    BadgeLabel.Create(
                                        badge: SmallBadgeProps.Acquired,
                                        label: $"{Props.acquiredCount}",
                                        bold: true)
                                }
                            )),
                        Square.Create(
                            radius: 2,
                            className: new ClassName
                            {
                                "flex-grow-1",
                                "themed",
                                "tint-sand--1"
                            },
                            children: HStack.Create(
                                className: new ClassName
                                {
                                    "justify-content-center",
                                    "p-2"
                                },
                                gap: 1,
                                children: new Children
                                {
                                    BadgeLabel.Create(
                                        badge: SmallBadgeProps.Unacquired,
                                        label: $"{Props.unacquiredCount}",
                                        bold: true)
                                }
                            )),
                    }
                );
            }
        }

        [RishValueType]
        public struct EntityStatsProps
        {
            public int acquiredCount;
            public int unacquiredCount;
        }
    }
}