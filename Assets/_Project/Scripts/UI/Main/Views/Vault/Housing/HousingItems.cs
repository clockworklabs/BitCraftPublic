using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class HousingItems : RishElement<HousingItemsProps, HousingItemsState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
            }

            void IPropsListener.PropsDidChange()
            {
                LoadHousingItems();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => CollectiblesGrid.Create(
                key: 1000 + (Props.filterType.HasValue ? (ulong)Props.filterType.Value : 0),
                collectibles: State.HousingItems);

            private void LoadHousingItems()
            {
                using (ManagedContext.New())
                {
                    var HousingItems = new RishList<CollectibleInfo>();

                    for (var i = 0; i < Player.Local.Vault.Collectibles.Count; i++)
                    {
                        var collectible = Player.Local.Vault.Collectibles[i];
                        var collectibleDesc = CollectibleDesc.Get(collectible.Id);

                        if (collectibleDesc.CollectibleType != CollectibleType.HousingWalls && collectibleDesc.CollectibleType != CollectibleType.HousingFloor)
                        {
                            continue;
                        }

                        if (Props.filterType.HasValue)
                        {
                            if (collectibleDesc.CollectibleType != Props.filterType.Value)
                            {
                                continue;
                            }
                        }

                        if (!LocalizedSearch.Matches(collectibleDesc.Name, Props.searchText))
                        {
                            continue;
                        }

                        HousingItems.Add(new CollectibleInfo
                        {
                            index = i,
                            id = collectible.Id,
                            isActivated = collectible.Activated,
                            quantity = collectible.Count,
                        });
                    }

                    if (Props.sortType.HasValue)
                    {
                        HousingItems.Sort(Props.sortType.Value);
                    }

                    SetHousingItems(HousingItems);
                }
            }

            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadHousingItems();
                }
            }
        }

        [RishValueType]
        public struct HousingItemsProps
        {
            public RishString searchText;
            public SortType? sortType;
            public CollectibleType? filterType;
        }

        [RishValueType]
        public struct HousingItemsState
        {
            public RishList<CollectibleInfo> HousingItems;
        }
    }
}