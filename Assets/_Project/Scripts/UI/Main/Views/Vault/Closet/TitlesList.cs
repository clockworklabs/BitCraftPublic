using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class TitlesList : RishElement<TitlesListProps>
        {
            protected override Element Render()
            {
                var titles = new Children();

                foreach (var collectibleInfo in Props.titles)
                {
                    var collectibleDesc = CollectibleDesc.Get(collectibleInfo.id);

                    titles.Add(AppearanceContextual.Create(
                        content: AbstractDropdown.Option.Create(
                            selected: collectibleInfo.isActivated,
                            option: new DropdownOption
                            {
                                icon = collectibleInfo.isActivated ? BasicIcons.User : BasicIcons.None,
                                label = collectibleDesc.Name,
                                index = collectibleInfo.index,
                            },
                            action: OnTitleSelected),
                        index: collectibleInfo.index,
                        quantity: collectibleInfo.quantity,
                        isActivated: collectibleInfo.isActivated,
                        locked: collectibleDesc.Locked));
                }

                return VScrollView.Create(
                    className: "flex-grow-1",
                    elementsSize: 80,
                    gap: 1,
                    children: titles
                );
            }

            private static void OnTitleSelected(int index) => LocalPlayerAction.ToggleCollectible(index);
        }

        [RishValueType]
        public struct TitlesListProps
        {
            public RishList<CollectibleInfo> titles;
        }
    }
}