using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class H5 : RishElement<H5Props>
    {
        protected override Element Render() => HierarchicalLabel.Create(
            attributes: Props.attributes,
            level: HierarchicalLabel.Level.Heading5,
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
    public struct H5Props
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