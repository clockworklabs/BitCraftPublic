using System;
using System.Linq;
using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class BiomesScreen : RishElement<BiomesScreenProps, BiomesScreenState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                var biomes = SpacetimeService.conn.Db.BiomeDesc.Iter().Where(entry => entry.IsVisibleInCompendium());
                var biome = biomes.FirstOrDefault(entry => entry.BiomeType == Props.initialSelectedEntityId)
                    ?? biomes.OrderBy(entry => entry.BiomeType).FirstOrDefault();
                SetSelectedBiomeId(biome != null ? (int?)biome.BiomeType : null);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var entries = new Children();
                foreach (var biome in SpacetimeService.conn.Db.BiomeDesc.Iter()
                    .Where(entry => entry.IsVisibleInCompendium()).OrderBy(entry => entry.Name))
                {
                    if (!LocalizedSearch.Matches(biome.Name, State.nameFilter)) continue;
                    entries.Add(AbstractDropdown.Option.Create(
                        selected: State.selectedBiomeId == biome.BiomeType,
                        option: new DropdownOption { index = biome.BiomeType, label = biome.Name },
                        action: OnBiomeSelected));
                }

                var selected = State.selectedBiomeId.HasValue
                    ? SpacetimeService.conn.Db.BiomeDesc.BiomeType.Find((byte)State.selectedBiomeId.Value)
                    : null;
                return HStack.Create(
                    className: "flex-grow-1",
                    gap: 3,
                    children: new Children
                    {
                        ComplexContainer.Create(
                            className: "compendium-selector",
                            content: VStack.Create(
                                className: "p-5",
                                gap: 3,
                                children: new Children
                                {
                                    TextInput.Create(
                                        value: State.nameFilter,
                                        updateOnEveryKeystroke: true,
                                        displayValue: "Search",
                                        displayValueIsPlaceholder: true,
                                        onChange: OnNameFilterChanged),
                                    VScrollView.Create(className: "compendium-knowledge-tags", gap: 2, children: entries)
                                }),
                            borderDetails: RTLDetails.Simple()),
                        selected.IsVisibleInCompendium()
                            ? EntityDetails.Create(
                                key: selected.BiomeType,
                                type: EntityType.Biome,
                                id: selected.BiomeType,
                                iconAddress: selected.IconAddress,
                                name: selected.Name,
                                initialTab: Props.initialInteractionId != 0 && Props.initialSelectedEntityId == selected.BiomeType
                                    ? Props.initialDetailTab : EntityDetailTab.Obtain,
                                initialInteractionId: Props.initialSelectedEntityId == selected.BiomeType ? Props.initialInteractionId : 0,
                                entityNavigationAction: Props.entityNavigationAction)
                            : Element.Null
                    });
            }

            private void OnBiomeSelected(int id) => SetSelectedBiomeId((int?)id);
            private void OnNameFilterChanged(string text) => SetNameFilter(text);
        }

        [RishValueType]
        public struct BiomesScreenProps
        {
            public int initialSelectedEntityId;
            public EntityDetailTab initialDetailTab;
            public int initialInteractionId;
            [IgnoreComparison]
            public Action<EntityType, int, EntityDetailTab, int> entityNavigationAction;
        }

        [RishValueType]
        public struct BiomesScreenState
        {
            public RishString nameFilter;
            public int? selectedBiomeId;
        }
    }
}