using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class ItemTypeDropdown : RishElement<ItemTypeDropdownProps>
    {
        protected override Element Render()
        {
            var options = new RishList<DropdownOption>
            {
                "Food"
            };
            foreach (var equipmentSlot in EquipmentSlot.AllEquipmentSlots)
            {
                options.Add(equipmentSlot.GetName());
            }
            options.Add("Cargo");

            return Dropdown.Create(
                name: Props.attributes.name,
                className: Props.attributes.className,
                style: Props.attributes.style,
                disabled: Props.disabled,
                options: options,
                index: (int)Props.value,
                placeholder: "All Types",
                action: OnChange);
        }

        private void OnChange(int value) => Props.onChange?.Invoke((ItemFilterType)value);
    }

    public struct ItemFilterType
    {
        private const int FoodIndex = 1;
        private static readonly int CargoIndex = EquipmentSlot.AllEquipmentSlots.Count + 2;

        private int _value;

        public bool IsAll => _value <= 0;
        public bool IsFood => _value == FoodIndex;
        public bool IsEquipment => _value > FoodIndex && _value < CargoIndex;
        public bool IsCargo => _value == CargoIndex;

        public static ItemFilterType Food() => new() { _value = FoodIndex };
        public static ItemFilterType Equipment(EquipmentSlotType equipmentSlot) => new() { _value = (int)equipmentSlot + 2 };
        public static ItemFilterType Cargo() => new() { _value = CargoIndex };

        public EquipmentSlotType GetEquipmentSlot() => IsFood
            ? EquipmentSlotType.None
            : (EquipmentSlotType)(_value - 2);

        public static explicit operator ItemFilterType(int value) => new() { _value = value + 1 };
        public static explicit operator int(ItemFilterType value) => value._value - 1;
    }

    [RishValueType]
    public struct ItemTypeDropdownProps
    {
        [Expand]
        public VisualAttributes attributes;

        public ItemFilterType value;
        public bool disabled;

        [IgnoreComparison]
        public Action<ItemFilterType> onChange;
    }
}