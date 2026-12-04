using System;
using Motion;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SearchBar : RishElement<SearchBarProps, SearchBarState>, IMountingListener, IPropsListener<SearchBarProps>
    {
        public const float LazyTime = 0.5f; // TODO: We're doing the same in ShopFilters. We should make a Form element with this as its default behavior.

        private CountdownId LazyCountdown { get; set; }

        void IMountingListener.ElementDidMount() { }
        void IMountingListener.ElementWillUnmount()
        {
            LazyCountdown.Stop();
        }

        void IPropsListener<SearchBarProps>.PropsDidChange(SearchBarProps? prev)
        {
            if (prev.HasValue && RishUtils.SmartCompare(prev.Value.value, Props.value)) return;

            SetValue(Props.value);
        }
        void IPropsListener<SearchBarProps>.PropsWillChange() { }

        protected override Element Render() => AbstractInputField.Create(
            name: Props.attributes.name,
            className: Props.attributes.className + "submit-text-input",
            style: Props.attributes.style,
            value: State.value,
            size: Props.size,
            displayValue: Props.placeholder.IsEmpty ? "Search" : Props.placeholder,
            displayValueIsPlaceholder: true,
            maxLength: Props.maxLength,
            autoFocus: Props.autoFocus,
            updateOnEveryKeystroke: true,
            disabled: Props.disabled,
            alignment: TextAnchor.MiddleLeft,
            onChange: Sappy.OnChange,
            invalid: Props.invalid,
            rightChildren: State.value.IsEmpty
                ? Element.Null
                : SmallButton.Create(
                    action: Sappy.Clear,
                    icon: BasicIcons.Cross,
                    type: SmallButton.Type.Secondary));

        [SapTarget]
        private void OnChange(string value)
        {
            SetValue(value);

            LazyCountdown.Stop();
            LazyCountdown = DoMotion.Countdown(LazyTime, Sappy.ReportChange);
        }

        [SapTarget]
        private void Clear()
        {
            SetValue((string)null);
            LazyCountdown.Stop();
            ReportChange();
        }

        [SapTarget]
        private void ReportChange() => Props.onChange?.Invoke(State.value);
    }

    [RishValueType]
    public struct SearchBarProps
    {
        [Expand]
        public VisualAttributes attributes;
        public bool disabled;
        public RishString value;
        public RishString placeholder;

        public AbstractInputField.Size size;

        public int? maxLength;
        public bool autoFocus;

        public bool invalid;

        [IgnoreComparison]
        public Action<string> onChange;
    }

    [RishValueType]
    public struct SearchBarState
    {
        public RishString value;
    }
}