using System;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TextInput : RishElement<TextInputProps>
    {
        protected override Element Render() => AbstractInputField.Create(
            name: Props.attributes.name,
            className: Props.attributes.className,
            style: Props.attributes.style,
            size: Props.size,
            context: Props.context,
            value: Props.value,
            displayValue: Props.displayValue,
            displayValueIsPlaceholder: Props.displayValueIsPlaceholder,
            maxLength: Props.maxLength,
            autoFocus: Props.autoFocus,
            updateOnEveryKeystroke: Props.updateOnEveryKeystroke,
            richTextEnabled: Props.richTextEnabled,
            disabled: Props.disabled,
            invalid: Props.invalid,
            multiline: false,
            isPassword: Props.isPassword,
            alignment: Props.alignment switch
            {
                TextAlignment.Left => TextAnchor.MiddleLeft,
                TextAlignment.Center => TextAnchor.MiddleCenter,
                TextAlignment.Right => TextAnchor.MiddleRight
            },
            skipI18N: Props.skipI18N,
            onChange: SappyProps.OnChange);
    }

    [RishValueType]
    public struct TextInputProps
    {
        [Expand]
        public VisualAttributes attributes;

        public AbstractInputField.Size size;
        public UIContext context;

        public RishString value;
        public RishString displayValue;
        public bool displayValueIsPlaceholder;
        public bool skipI18N;
        public int? maxLength;
        public bool autoFocus;

        public bool updateOnEveryKeystroke;

        public bool richTextEnabled;

        public bool disabled;
        public bool invalid;
        public bool isPassword;

        public TextAlignment alignment;

        public Action<string> onChange;
    }
}