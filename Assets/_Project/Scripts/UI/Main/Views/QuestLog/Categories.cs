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
        public partial class Categories : RishElement<QuestGroupDropdownProps, QuestGroupDropdownState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                Setup();
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                return VStack.Create(
                    gap: 0,
                    children: State.options
                );
            }

            [SapTarget]
            private void OnGroupSelected(int option)
            {
                SetSelectedIndex(option);
                Props.onGroupSelected?.Invoke(option > 0 ? Props.groupData[option].Name : "");
                Setup();
            }

            private void Setup()
            {
                using (ManagedContext.New())
                {
                    var options = new Children();
                    var index = 0;
                    foreach (var group in Props.groupData)
                    {
                        options.Add(CategoryButton.Create(
                            selected: State.selectedIndex == index,
                            label: $"{{0}} ({{1}})|~{group.Name}|~{group.AvailableCount}",
                            icon: group.Icon,
                            index: index,
                            onGroupSelected: Sappy.OnGroupSelected
                        ));
                        index++;
                    }
                    SetOptions(options);
                }
            }
        }

        [RishValueType]
        public struct QuestGroupDropdownProps
        {
            public RishList<GroupData> groupData;

            [IgnoreComparison]
            public Action<RishString> onGroupSelected;
        }

        [RishValueType]
        public struct QuestGroupDropdownState
        {
            public Children options;
            public int selectedIndex;
        }
    }
}