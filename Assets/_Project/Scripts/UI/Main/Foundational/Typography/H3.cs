using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class H3 : RishElement<H3Props>
    {
        protected override Element Render() => HierarchicalLabel.Create(
            attributes: Props.attributes,
            level: HierarchicalLabel.Level.Heading3,
            skipI18N: Props.skipI18N,
            forceIfEmpty: Props.forceIfEmpty,
            enableRichText: Props.enableRichText,
            parseEscapeSequences: Props.parseEscapeSequences,
            parseHyperlinks: Props.parseHyperlinks,
            text: Props.text,
            outlineAttributes: Props.outlineAttributes,
            showOutline: Props.showOutline);
    }

    [RishValueType]
    public struct H3Props
    {
        [Expand]
        public VisualAttributes attributes;

        public bool skipI18N;

        public bool forceIfEmpty;

        public bool enableRichText;
        public bool parseEscapeSequences;
        public bool parseHyperlinks;

        public RishString text;

        [Expand]
        public VisualAttributes outlineAttributes;
        public bool showOutline;
    }
}