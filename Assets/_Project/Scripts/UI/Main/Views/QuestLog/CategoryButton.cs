using System;
using BitCraft.Onboarding.New;
using BitCraft.StaticData;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class CategoryButton : RishElement<CategoryButtonProps>
        {
            protected override Element Render()
            {
                return AbstractDropdown.Option.Create(
                    selected: Props.selected,
                    option: new DropdownOption { label = Props.label, icon = Props.icon, index = Props.index },
                    action: Sappy.OnGroupSelected
                );
            }

            [SapTarget]
            private void OnGroupSelected(int index)
            {
                Props.onGroupSelected?.Invoke(index);
            }
        }

        [RishValueType]
        public struct CategoryButtonProps
        {
            public bool selected;
            public RishString label;
            public RishString icon;
            public int index;

            [IgnoreComparison]
            public Action<int> onGroupSelected;
        }
    }
}