using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class StickyLimits : RishElement<StickyLimitsProps>
    {
        protected override Element Render() => Props.content;
    }

    [RishValueType]
    public struct StickyLimitsProps
    {
        public Element content;
    }
}