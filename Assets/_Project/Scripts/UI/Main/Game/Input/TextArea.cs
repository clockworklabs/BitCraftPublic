using System;
using RishUI;

using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TextArea : RishElement<TextAreaProps>
    {
        protected override Element Render()
        {
            var limitedInLength = Props.maxLength.HasValue;
            var remaining = Props.maxLength.HasValue
                ? Props.maxLength - Props.value.Length
                : 0;

            return AbstractInputField.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                context: Props.context,
                value: Props.value,
                maxLength: default,
                autoFocus: Props.autoFocus,
                updateOnEveryKeystroke: true,
                richTextEnabled: Props.richTextEnabled,
                disabled: Props.disabled,
                invalid: Props.invalid || remaining < 0,
                multiline: true,
                isPassword: false,
                alignment: TextAnchor.UpperLeft,
                onChange: SappyProps.OnChange,
                skipI18N: Props.skipI18N,
                rightChildren: limitedInLength
                    ? H6.Create(
                        className: new ClassName
                        {
                            "alpha-7",
                            remaining >= 0
                                ? new ClassName
                                {
                                    "themed",
                                    "text-azure"
                                }
                                : "text-red"
                        },
                        text: $"{{0}}/{{1}}|~{remaining}|~{Props.maxLength}")
                    : Element.Null);
        }
    }

    [RishValueType]
    public struct TextAreaProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public RishString value;
        public int? maxLength;
        public bool autoFocus;

        public bool richTextEnabled;
        public bool skipI18N;

        public bool disabled;
        public bool invalid;

        [IgnoreComparison]
        public Action<string> onChange;
    }
}