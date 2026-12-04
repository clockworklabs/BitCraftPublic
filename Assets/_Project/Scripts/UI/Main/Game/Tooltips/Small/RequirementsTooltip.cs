using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class RequirementsTooltip : RishElement<RequirementsTooltipProps>
    {
        protected override Element Render()
        {
            if (Props.title.IsEmpty && !Props.requirements.IsValid)
            {
                return Props.content;
            }

            var requirements = new Children();
            foreach (var requirementText in Props.requirements)
            {
                requirements.Add(P.Create(
                    className: !requirementText.isRequirementMet ? "text-red" : string.Empty,
                    text: requirementText.text,
                    enableRichText: true,
                    parseEscapeSequences: true));
            }

            return SmallTooltip.Create(
                content: Props.content,
                tooltipContent: VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        H6.Create(text: !Props.title.IsEmpty ? Props.title : "Requirements", enableRichText: true, parseEscapeSequences: true),
                        VStack.Create(
                            gap: 1,
                            children: requirements)
                    }),
                anchor: Props.anchor,
                showTip: Props.showTip);
        }
    }

    [RishValueType]
    public struct RequirementsTooltipProps
    {
        public Element content;
        public RishString title;
        public RishList<RequirementText> requirements;
        public TooltipAnchor anchor;
        public bool showTip;
    }

    public struct RequirementText
    {
        public RishString text;
        public bool isRequirementMet;
    }
}