using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EmpireModal
    {
        private partial class RankBadge : RishElement<RankBadgeProps>
        {
            protected override Element Render() => Square.Create(
                className: new ClassName
                {
                    "position-absolute",
                    "top-0",
                    "left-0",
                    "themed",
                    "tint-sand--2",
                    "p-2",
                },
                children: H6.Create(text: $"Rank {{0}}|~{Props.rank + 1}"));
        }

        [RishValueType]
        public struct RankBadgeProps
        {
            public byte rank;
        }
    }
}