using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VStack : RishElement<VStackProps>
    {
        protected override Element Render() => Roots.Stack.Create(
            attributes: Props.attributes,
            direction: Roots.Stack.Direction.Vertical,
            reverse: Props.reversed,
            gap: Props.gap.GetSizeInPixels(),
            separator: Props.separator,
            children: Props.children);
    }

    [RishValueType]
    public struct VStackProps
    {
        [Expand]
        public VisualAttributes attributes;
        public bool reversed;
        public Spacer gap;
        public Element separator;
        public Children children;
    }
}