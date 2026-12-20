using System;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class NumericInput : RishElement<NumericInputProps>
    {
        protected override Element Render()
        {
            var leftButton = Props.step > 0 ? SmallButton.Create(context: Props.context, disabled: Props.disabled || (Props.range.HasValue && Props.value - Props.step < Props.range.Value.x), icon: BasicIcons.Minus, action: Sappy.Decrease) : Element.Null;
            var rightButton = Props.step > 0 ? SmallButton.Create(context: Props.context, disabled: Props.disabled || (Props.range.HasValue && Props.value + Props.step > Props.range.Value.y), icon: BasicIcons.Plus, action: Sappy.Increase) : Element.Null;
            var maxButton = Props.range.HasValue && Props.showMax ? SmallButton.Create(context: Props.context, disabled: Props.disabled || Props.value >= Props.range.Value.y, label: "Max", action: Sappy.SetToMax) : Element.Null;

            var invalid = Props.range.HasValue && (Props.value < Props.range.Value.x || Props.value > Props.range.Value.y);

            var isInfinite = Props.disabled && Props.value == int.MaxValue;

            var inputField = AbstractInputField.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                context: Props.context,
                type: AbstractInputField.Type.Integer,
                value: $"{Props.value}",
                displayValue: Props.displayValue.IsEmpty
                    ? isInfinite
                        ? $"<style=icon>{{0}}</style>|~{BasicIcons.Infinite}"
                        : Props.showRange && Props.range != null
                            ? $"{{0}}/{{1}}|~{Props.value}|~{Props.range.Value.y}"
                            : string.Empty
                    : Props.displayValue,
                updateOnEveryKeystroke: Props.updateOnEveryKeystroke,
                alignment: Props.alignment ?? TextAnchor.MiddleCenter,
                autoFocus: !Props.disabled && Props.autoFocus,
                richTextEnabled: isInfinite,
                disabled: Props.disabled,
                onChange: Sappy.OnTextChange,
                invalid: invalid,
                skipI18N: Props.skipI18N,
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
                            isInteger: true,
                            step: Props.step,
                            range: Props.range.Value,
                            showNotches: Props.step > 1 || (Props.step > 0 && (Props.range.Value.y - Props.range.Value.x) / (float)Props.step <= 10),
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
        private void OnChange(float v) => OnChange(Mathf.RoundToInt(v));
        private void OnChange(int v) => Props.onChange?.Invoke(v);

        [SapTarget]
        private void OnTextChange(string v)
        {
            if (int.TryParse(v, out var value))
            {
                OnChange(value);
            }
        }
    }

    [RishValueType]
    public struct NumericInputProps
    {
        [Expand]
        public VisualAttributes attributes;

        public UIContext context;

        public int value;
        public RishString displayValue;
        public Vector2Int? range;
        public bool autoFocus;

        public bool updateOnEveryKeystroke;

        public bool disabled;

        public int step;
        public bool showRange;

        public bool showMax;
        public bool showSlider;
        public bool skipI18N;

        public TextAnchor? alignment;

        [IgnoreComparison]
        public Action<int> onChange;
    }
}