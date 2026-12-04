using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SimpleTooltip : RishElement<SimpleTooltipProps>
    {
        protected override Element Render()
        {
            var tooltipClassName = Props.error ? "text-red" : null;
            const int tooltipGap = 2;
            var tooltipChildren = Props.title.IsEmpty && Props.text.IsEmpty
                ? Children.Null
                : new Children
                {
                    !Props.title.IsEmpty
                        ? H6.Create(
                            text: Props.title,
                            enableRichText: true,
                            parseEscapeSequences: true,
                            skipI18N: Props.skipI18N)
                        : Element.Null,
                    !Props.text.IsEmpty
                        ? P.Create(
                            text: Props.text,
                            enableRichText: true,
                            parseEscapeSequences: true,
                            skipI18N: Props.skipI18N)
                        : Element.Null
                };

            var tooltipContent = tooltipChildren.IsValid
                ? Props.horizontalStack
                    ? HStack.Create(className: tooltipClassName, gap: tooltipGap, children: tooltipChildren)
                    : VStack.Create(className: tooltipClassName, gap: tooltipGap, children: tooltipChildren)
                : Element.Null;

            return SmallTooltip.Create(
                content: Props.content,
                tooltipContent: tooltipContent,
                anchor: Props.anchor,
                showTip: Props.showTip);
        }
    }

    [RishValueType]
    public struct SimpleTooltipProps
    {
        public Element content;
        public RishString title;
        public RishString text;
        public TooltipAnchor anchor;
        public bool showTip;
        public bool error;
        public bool skipI18N;
        public bool horizontalStack;
    }
}