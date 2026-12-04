using System.Globalization;
using BitCraft.Internationalization;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class HierarchicalLabel : RishElement<HierarchicalLabelProps, HierarchicalLabelState>, IMountingListener
    {
        public enum Level { Body, Heading6, Heading5, Heading4, Heading3, Heading2, Heading1 }

        private static SapStem<string> OnInspectionStem { get; } = new();
        public static SapTargets<string> OnInspection => OnInspectionStem.Targets;

        private LanguageContext _context;
        private LanguageContext Context
        {
            get => _context;
            set
            {
                _context?.OnLanguageUpdate.Remove(Sappy.OnLanguageUpdate);
                value?.OnLanguageUpdate.Add(Sappy.OnLanguageUpdate);
                _context = value;
            }
        }

        void IMountingListener.ElementDidMount()
        {
            Context = GetFirstAncestorOfType<LanguageContext>();
            LabelInspection.OnInspection.Add(Sappy.SetInspecting);
            UserPrefs.UIFontSizePreset.ValueChanged += UIFontSizePreset_OnValueChanged;
        }

        void IMountingListener.ElementWillUnmount()
        {
            Context = null;
            LabelInspection.OnInspection.Remove(Sappy.SetInspecting);
            UserPrefs.UIFontSizePreset.ValueChanged -= UIFontSizePreset_OnValueChanged;
        }

        protected override Element Render()
        {
            if (Props.text.IsEmpty && !Props.forceIfEmpty) return Element.Null;

            var text = Props.skipI18N ? I18N.Unsanitize(Props.text.value) : I18N.Get(Props.text, Context?.Language);

            if (string.IsNullOrEmpty(text) && !Props.forceIfEmpty) return Element.Null;

            // Normalize authored line endings after localization so carriage returns
            // cannot reset the text position and draw the next line over the previous one.
            text = text?.Replace("\r\n", "\n").Replace('\r', '\n');

            text = Props.parseHyperlinks ? Hyperlinks.Parse(text, !Props.enableRichText) : text;

            var style = Props.level switch
            {
                Level.Body => "p",
                Level.Heading6 => "h6",
                Level.Heading5 => "h5",
                Level.Heading4 => "h4",
                Level.Heading3 => "h3",
                Level.Heading2 => "h2",
                Level.Heading1 => "h1"
            };

            var usingNoto = Context?.Language.Script != Scripts.Latin;
            var weight = Props.level switch
            {
                Level.Body => usingNoto ? 500 : 400,
                Level.Heading6 => 700,
                Level.Heading5 => usingNoto ? 900 : 700,
                Level.Heading4 => usingNoto ? 900 : 700,
                Level.Heading3 => usingNoto ? 900 : 700,
                Level.Heading2 => usingNoto ? 900 : 700,
                Level.Heading1 => usingNoto ? 900 : 700
            };

            var isMiniStyle = !Props.inlineStyle.IsEmpty && Props.inlineStyle.value == "mini";
            var richTextTags = Props.inlineStyle.IsEmpty || isMiniStyle
                ? GetTypographyTags(Props.level, isMiniStyle, UserPrefs.UIFontSizePreset)
                : (opening: $"<style={Props.inlineStyle.value}>", closing: "</style>");

            var openingTags = $"{richTextTags.opening}<font-weight={weight}>";
            var closingTags = $"</font-weight>{richTextTags.closing}";
            if (Props.level > Level.Heading6 && !usingNoto)
            {
                openingTags = $"{openingTags}<uppercase>";
                closingTags = $"</uppercase>{closingTags}";
            }
            if (!Props.enableRichText)
            {
                openingTags = $"{openingTags}<noparse>";
                closingTags = $"</noparse>{closingTags}";
            }

            var styledText = $"{openingTags}{text}{closingTags}";

            var attributes = Props.attributes;
            if (State.inspecting)
            {
                attributes += "pointer-detection";
            }

            Element content;
            if (Props.showOutline)
            {
                content = Div.Create(
                    attributes: attributes,
                    children: new Children
                    {
                        Label.Create(
                            name: Props.outlineAttributes.name,
                            className: Props.outlineAttributes.className + new ClassName
                            {
                                "outline",
                                "absolute-fill",
                                style,
                                Props.extraClassName
                            },
                            style: Props.outlineAttributes.style,
                            text: styledText,
                            parseEscapeSequences: Props.parseEscapeSequences,
                            zPosition: Props.zPosition),
                        Label.Create(
                            className: style + Props.extraClassName,
                            text: styledText,
                            parseEscapeSequences: Props.parseEscapeSequences,
                            displayTooltipWhenElided: true,
                            tooltip: text,
                            zPosition: Props.zPosition)
                    });
            }
            else
            {
                content = Label.Create(
                    name: attributes.name,
                    className: attributes.className + style + Props.extraClassName,
                    style: attributes.style,
                    text: styledText,
                    parseEscapeSequences: Props.parseEscapeSequences,
                    displayTooltipWhenElided: true,
                    tooltip: text,
                    zPosition: Props.zPosition);
            }

            return State.inspecting
                ? Roots.AbstractButton.Create(
                    action: Sappy.InspectLabel,
                    normal: StopPointerDownPropagation.Create(content: content))
                : content;
        }

        [SapTarget]
        private void OnLanguageUpdate() => Dirty();

        [SapTarget]
        private void InspectLabel() => OnInspectionStem.Send(Props.text);

        [SapTarget]
        private void SetInspecting(bool value) => RishSetInspecting(value);

        private void UIFontSizePreset_OnValueChanged(UserPrefs.UIFontSizePresetOption _) => Dirty();

        private static (string opening, string closing) GetTypographyTags(Level level, bool mini, UserPrefs.UIFontSizePresetOption preset)
        {
            var bodyScale = GetBodyScale(preset);

            float lineHeight = level switch
            {
                Level.Heading1 => 120f,
                Level.Heading2 => 86f,
                Level.Heading3 => 62f,
                Level.Heading4 => 46f,
                Level.Heading5 => 32f,
                Level.Heading6 => 32f,
                _ => mini ? 22f : 42f
            };

            float cspace = level switch
            {
                Level.Heading1 => 25.6f,
                Level.Heading2 => 18f,
                Level.Heading3 => 12.8f,
                Level.Heading4 => 9f,
                Level.Heading5 => 6.4f,
                _ => 0f
            };

            var scale = level switch
            {
                Level.Body => bodyScale,
                Level.Heading1 => 1f,
                Level.Heading2 => 1f,
                Level.Heading3 => 1f,
                _ => GetLowerHeadingScale(preset)
            };
            lineHeight *= scale;
            cspace *= scale;

            var lineHeightTag = $"<line-height={FormatValue(lineHeight)}pt>";
            if (cspace > 0f)
            {
                return (
                    $"{lineHeightTag}<cspace={FormatValue(cspace)}px>",
                    "</cspace></line-height>");
            }

            return (lineHeightTag, "</line-height>");
        }

        private static float GetBodyScale(UserPrefs.UIFontSizePresetOption preset) => preset switch
        {
            UserPrefs.UIFontSizePresetOption.Default => 1f,
            UserPrefs.UIFontSizePresetOption.Large => 1.15f,
            UserPrefs.UIFontSizePresetOption.ExtraLarge => 1.35f,
            _ => 1f
        };

        private static float GetLowerHeadingScale(UserPrefs.UIFontSizePresetOption preset) => preset switch
        {
            UserPrefs.UIFontSizePresetOption.Default => 1f,
            UserPrefs.UIFontSizePresetOption.Large => 1.05f,
            UserPrefs.UIFontSizePresetOption.ExtraLarge => 1.1f,
            _ => 1f
        };

        private static string FormatValue(float value)
        {
            var rounded = value % 1 == 0 ? value.ToString("0", CultureInfo.InvariantCulture) : value.ToString("0.##", CultureInfo.InvariantCulture);
            return rounded;
        }
    }

    [RishValueType]
    public struct HierarchicalLabelProps
    {
        public VisualAttributes attributes;

        public HierarchicalLabel.Level level;

        public ClassName extraClassName;

        public bool skipI18N;

        public bool forceIfEmpty;

        public bool enableRichText;
        public bool parseEscapeSequences;
        public bool parseHyperlinks;

        public RishString inlineStyle;

        public RishString text;

        public VisualAttributes outlineAttributes;
        public bool showOutline;

        public float zPosition;
    }

    [RishValueType]
    public struct HierarchicalLabelState
    {
        public bool inspecting;

        [Default]
        private static HierarchicalLabelState Default => new() { inspecting = LabelInspection.Inspecting };
    }
}
