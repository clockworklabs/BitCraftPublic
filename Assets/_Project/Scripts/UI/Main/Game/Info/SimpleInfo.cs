using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SimpleInfo : RishElement<SimpleInfoProps>
    {
        protected override Element Render() => Info.Create(
            context: Props.context,
            tooltipContent: VStack.Create(
                gap: 3,
                children: new Children
                {
                    !Props.title.IsEmpty ? H6.Create(text: Props.title) : Element.Null,
                    P.Create(text: Props.text)
                }),
            side: Props.side);
    }

    [RishValueType]
    public struct SimpleInfoProps
    {
        public UIContext context;
        public RishString title;
        public RishString text;
        public Info.TooltipSide side;
    }
}