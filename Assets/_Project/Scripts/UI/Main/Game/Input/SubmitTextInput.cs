using System;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SubmitTextInput : RishElement<SubmitTextInputProps>
    {
        protected override Element Render() => Form.Create(
            content: AbstractInputField.Create(
                name: Props.attributes.name,
                className: Props.attributes.className + "submit-text-input",
                style: Props.attributes.style,
                context: Props.context,
                value: $"{Props.value}",
                invalid: Props.invalid,
                displayValue: Props.displayValue,
                displayValueIsPlaceholder: Props.displayValueIsPlaceholder,
                maxLength: Props.maxLength,
                autoFocus: Props.autoFocus,
                updateOnEveryKeystroke: true,
                disabled: Props.disabled,
                alignment: TextAnchor.MiddleLeft,
                onChange: Sappy.OnChange,
                skipI18N: Props.skipI18N,
                rightChildren: SmallButton.Create(
                    context: Props.context,
                    soundType: Props.type,
                    label: Props.buttonLabel.IsEmpty ? "Submit" : Props.buttonLabel,
                    disabled: Props.disabled || Props.buttonDisabled,
                    submitsForm: true,
                    action: Sappy.Submit)));

        [SapTarget]
        private void OnChange(string v) => Props.onChange?.Invoke(v);

        [SapTarget]
        private void Submit() => Props.submitAction?.Invoke();
    }

    [RishValueType]
    public struct SubmitTextInputProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;
        public ButtonType type;

        public RishString value;
        public RishString displayValue;
        public bool displayValueIsPlaceholder;
        public int? maxLength;
        public bool autoFocus;
        public bool skipI18N;

        public bool invalid;

        public bool disabled;
        public bool buttonDisabled;
        public RishString buttonLabel;

        [IgnoreComparison]
        public Action<string> onChange;

        [IgnoreComparison]
        public Action submitAction;

    }
}