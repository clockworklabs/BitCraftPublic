using System;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class NumericFloatInput : RishElement<NumericFloatInputProps>
    {
        protected override Element Render()
        {
            var leftButton = Props.step > 0 ? Div.Create(className: new ClassName { "position-absolute", "mx-2", "left-0", "top-50", "translate-y" }, children: SmallButton.Create(context: Props.context, disabled: Props.disabled || (Props.range.HasValue && Props.value - Props.step < Props.range.Value.x), icon: BasicIcons.Minus, action: Sappy.Decrease)) : Element.Null;
            var rightButton = Props.step > 0 ? Div.Create(className: new ClassName { "position-absolute", "mx-2", "right-0", "top-50", "translate-y" }, children: SmallButton.Create(context: Props.context, disabled: Props.disabled || (Props.range.HasValue && Props.value + Props.step > Props.range.Value.y), icon: BasicIcons.Plus, action: Sappy.Increase)) : Element.Null;
            var maxButton = Props.range.HasValue && Props.showMax ? SmallButton.Create(context: Props.context, disabled: Props.disabled || Props.value >= Props.range.Value.y, label: "Max", action: Sappy.SetToMax) : Element.Null;

            var invalid = Props.range.HasValue && (Props.value < Props.range.Value.x || Props.value > Props.range.Value.y);

            var isInfinite = Props.disabled && Props.value == float.MaxValue;

            var inputField = AbstractInputField.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                context: Props.context,
                type: AbstractInputField.Type.Float,
                value: $"{Props.value}",
                skipI18N: Props.skipI18N,
                displayValue: Props.displayValue.IsEmpty
                    ? isInfinite
                        ? $"<style=icon>{{0}}</style>|~{BasicIcons.Infinite}"
                        : Props.showRange && Props.range != null
                            ? $"{{0}}/{{1}}|~{Props.value}|~{Props.range.Value.y}"
                            : string.Empty
                    : Props.displayValue,
                alignment: Props.alignment ?? TextAnchor.MiddleCenter,
                autoFocus: !Props.disabled && Props.autoFocus,
                richTextEnabled: isInfinite,
                disabled: Props.disabled,
                onChange: Sappy.OnTextChange,
                invalid: invalid,
                leftChildren: leftButton,
                rightChildren: new Children
                {
                    rightButton,
                    maxButton
                });

            if (Props.range.HasValue && Props.showSlider)
            {
                return VStack.Create(
                    gap: 3,
                    children: new Children
                    {
                        inputField,
                        Slider.Create(
                            value: Props.value,
                            isInteger: false,
                            step: Props.step,
                            range: Props.range.Value,
                            showNotches: Props.step > 1 || (Props.step > 0 && (Props.range.Value.y - Props.range.Value.x) / Props.step <= 10),
                            action: Sappy.OnChange)
                    });
            }

            return inputField;
        }

        [SapTarget]
        private void Decrease()
        {
            var v = Props.value - Props.step;
            if (Props.range.HasValue)
            {
                v = Mathf.Clamp(v, Props.range.Value.x, Props.range.Value.y);
            }
            OnChange(v);
        }
        [SapTarget]
        private void Increase()
        {
            var v = Props.value + Props.step;
            if (Props.range.HasValue)
            {
                v = Mathf.Clamp(v, Props.range.Value.x, Props.range.Value.y);
            }
            OnChange(v);
        }
        [SapTarget]
        private void SetToMax()
        {
            if (!Props.range.HasValue) return;

            OnChange(Props.range.Value.y);
        }

        [SapTarget]
        private void OnChange(float v) => Props.onChange?.Invoke(v);

        [SapTarget]
        private void OnTextChange(string v)
        {
            if (float.TryParse(v, out var value))
            {
                OnChange(value);
            }
        }
    }

    [RishValueType]
    public struct NumericFloatInputProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public float value;
        public RishString displayValue;
        public Vector2? range;
        public bool autoFocus;

        public bool disabled;

        public float step;
        public bool showRange;

        public bool showMax;
        public bool showSlider;
        public bool skipI18N;

        public TextAnchor? alignment;

        [IgnoreComparison]
        public Action<float> onChange;
    }
}