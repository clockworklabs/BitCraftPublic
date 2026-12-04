using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class TierDropdown : RishElement<TierDropdownProps>
    {
        protected override Element Render()
        {
            var options = new RishList<DropdownOption>();
            for (var i = 1; i <= 10; i++)
            {
                options.Add(TierFormat.LongName(i));
            }

            return Dropdown.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                disabled: Props.disabled,
                options: options,
                index: Props.value <= 0 ? -1 : Props.value - 1,
                placeholder: "All Tiers",
                action: OnChange);
        }

        private void OnChange(int value) => Props.onChange?.Invoke(value >= 0 ? value + 1 : -1);
    }

    [RishValueType]
    public struct TierDropdownProps
    {
        [Expand]
        public VisualAttributes attributes;

        public int value;
        public bool disabled;

        [IgnoreComparison]
        public Action<int> onChange;
    }
}