using System;
using RishUI;
using Roots;


namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class EntityFiltering : RishElement<EntityFilteringProps, EntityFilteringState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                SetNameFilter(Props.nameFilter);
                SetStateFilter(Props.stateFilter);
                SetTierFilter(Props.tierFilter);
            }

            void IPropsListener.PropsWillChange()
            {

            }

            protected override Element Render()
            {
                var itemFilterOptions = new RishList<DropdownOption>();
                for (var i = 0; i < (int)StateFilter.Count; i++)
                {
                    var itemFilterType = (StateFilter)i;
                    itemFilterOptions.Add(itemFilterType.GetText());
                }

                return VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        TextInput.Create(
                            value: State.nameFilter,
                            updateOnEveryKeystroke: true,
                            displayValue: "Search",
                            displayValueIsPlaceholder: true,
                            onChange: OnNameFilterChanged),
                        HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                !Props.hideStateFilter ? Dropdown.Create(
                                    className: "flex-basis-50",
                                    options: itemFilterOptions,
                                    index: (int)State.stateFilter,
                                    action: OnStateFilterChanged) : Element.Null,
                                TierDropdown.Create(
                                    className: Props.hideStateFilter ? "w-100" : "flex-basis-50",
                                    value: State.tierFilter,
                                    onChange: OnTierFilterChanged)
                            })
                    });
            }

            private void OnNameFilterChanged(string searchText)
            {
                SetNameFilter(searchText);
                Props.stateChangedAction?.Invoke(State);
            }

            private void OnStateFilterChanged(int index)
            {
                SetStateFilter((StateFilter)index);
                Props.stateChangedAction?.Invoke(State);
            }

            private void OnTierFilterChanged(int index)
            {
                SetTierFilter(index);
                Props.stateChangedAction?.Invoke(State);
            }
        }

        [RishValueType]
        public struct EntityFilteringProps
        {
            public bool hideStateFilter;
            public RishString nameFilter;
            public StateFilter stateFilter;
            public int tierFilter;

            [IgnoreComparison]
            public Action<EntityFilteringState> stateChangedAction;
        }

        [RishValueType]
        public struct EntityFilteringState
        {
            public RishString nameFilter;
            public StateFilter stateFilter;
            public int tierFilter;
        }
    }
}