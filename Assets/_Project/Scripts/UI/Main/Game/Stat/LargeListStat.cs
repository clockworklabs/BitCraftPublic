using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class LargeListStat : RishElement<LargeListStatProps>
    {
        protected override Element Render() => Square.Create(
            className: new ClassName
            {
                "themed",
                "tint-indigo--10"
            },
            radius: 1,
            children: HStack.Create(
                className: new ClassName
                {
                    "p-2",
                    "align-items-center"
                },
                gap: 2,
                children: new Children
                {
                    Props.iconOrBadge,
                    P.Create(text: Props.label),
                    Props.value
                }));
    }

    [RishValueType]
    public struct LargeListStatProps
    {
        public Element iconOrBadge;
        public RishString label;
        public Element value;
    }
}