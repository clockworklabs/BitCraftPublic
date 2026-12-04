using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class CharacterEquipmentTab
    {
        public partial class PresetButtons : RishElement<PresetButtonsProps>
        {
            protected override Element Render()
            {
                var children = new Children();
                for (int i = 0, n = Props.count; i <= n; i++)
                {
                    children.Add(PresetButton.Create(
                        index: i,
                        isEquipped: i == Props.equippedIndex,
                        isBeingInspected: i == Props.index,
                        onToggle: SappyProps.OnToggle));
                }
                return HStack.Create(gap: 1, children: children);
            }
        }

        [RishValueType]
        public struct PresetButtonsProps
        {
            public int index;
            public int count;
            public int equippedIndex;

            public Action<int> onToggle;
        }
    }
}