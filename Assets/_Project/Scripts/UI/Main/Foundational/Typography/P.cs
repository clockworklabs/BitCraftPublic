using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class P : RishElement<PProps>
    {
        protected override Element Render() => HierarchicalLabel.Create(
            attributes: Props.attributes,
            level: HierarchicalLabel.Level.Body,
            extraClassName: new ClassName { Props.monospace ? "monospace" : null, Props.mini ? "mini" : null, },
            skipI18N: Props.skipI18N,
            forceIfEmpty: Props.forceIfEmpty,
            enableRichText: Props.enableRichText,
            parseEscapeSequences: Props.parseEscapeSequences,
            parseHyperlinks: Props.parseHyperlinks,
            inlineStyle: Props.mini ? "mini" : null,
            text: Props.text,
            outlineAttributes: Props.outlineAttributes,
            showOutline: Props.showOutline && !Props.monospace);
    }

    [RishValueType]
    public struct PProps
    {
        [Expand]
        public VisualAttributes attributes;

        public bool skipI18N;

        public bool mini;
        public bool monospace;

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