using System.Collections.Generic;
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
            private static readonly HashSet<byte> HiddenBiomes = new()
            {
                (byte)Biome.Dev,
                (byte)Biome.Cave,
                (byte)Biome.TropicalCanopy,
                (byte)Biome.DesertedBeach,
                (byte)Biome.VolcanicCrag,
                (byte)Biome.UnchartedOcean
            };

            void IPropsListener.PropsDidChange()
            {
                var biome = SpacetimeService.conn.Db.BiomeDesc.BiomeType.Find((byte)Props.initialSelectedEntityId)
                    ?? SpacetimeService.conn.Db.BiomeDesc.Iter().Where(entry => !HiddenBiomes.Contains(entry.BiomeType)).OrderBy(entry => entry.BiomeType).FirstOrDefault();
                SetSelectedBiomeId(biome != null ? (int?)biome.BiomeType : null);
            }

            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var entries = new Children();
                foreach (var biome in SpacetimeService.conn.Db.BiomeDesc.Iter().OrderBy(entry => entry.Name))
                {
                    if (HiddenBiomes.Contains(biome.BiomeType))
                    {
                        continue;
                    }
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
                        selected != null
                            ? VScrollView.Create(
                                key: selected.BiomeType,
                                className: "flex-grow-1",
                                children: VStack.Create(
                                    className: new ClassName
                                    {
                                        "align-items-center",
                                        "text-center"
                                    },
                                    gap: 3,
                                    children: new Children
                                    {
                                        Image.Create(className: "compendium-details-icon", spriteAddress: selected.IconAddress),
                                        H3.Create(text: selected.Name),
                                        P.Create(className: "py-3", text: selected.Description)
                                    }))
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
        }

        [RishValueType]
        public struct BiomesScreenState
        {
            public RishString nameFilter;
            public int? selectedBiomeId;
        }
    }
}