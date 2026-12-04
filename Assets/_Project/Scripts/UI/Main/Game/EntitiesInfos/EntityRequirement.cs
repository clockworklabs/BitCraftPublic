using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityRequirement : RishElement<EntityRequirementProps>
    {
        protected override Element Render() => P.Create(
            className: Props.isRequirementMet
                ? new ClassName
                {
                    "themed",
                    "text-azure--5"
                }
                : "text-red",
            text: Props.text,
            enableRichText: true,
            parseEscapeSequences: true);
    }

    [RishValueType]
    public struct EntityRequirementProps
    {
        public RishString text;
        public bool isRequirementMet;
    }
}