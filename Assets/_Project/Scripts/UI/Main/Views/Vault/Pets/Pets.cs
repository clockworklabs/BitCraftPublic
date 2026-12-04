using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class Pets : RishElement<PetsProps, PetsState>, IMountingListener, IPropsListener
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
                LoadPets();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => CollectiblesGrid.Create(key: 1000, collectibles: State.pets);

            private void LoadPets()
            {
                using (ManagedContext.New())
                {
                    var pets = new RishList<CollectibleInfo>();

                    for (var i = 0; i < Player.Local.Vault.Collectibles.Count; i++)
                    {
                        var collectible = Player.Local.Vault.Collectibles[i];
                        var collectibleDesc = CollectibleDesc.Get(collectible.Id);

                        if (collectibleDesc.CollectibleType != CollectibleType.Pet)
                        {
                            continue;
                        }

                        if (!LocalizedSearch.Matches(collectibleDesc.Name, Props.searchText))
                        {
                            continue;
                        }

                        pets.Add(new CollectibleInfo
                        {
                            index = i,
                            id = collectible.Id,
                            isActivated = collectible.Activated,
                            quantity = collectible.Count
                        });
                    }

                    if (Props.sortType.HasValue)
                    {
                        pets.Sort(Props.sortType.Value);
                    }

                    SetPets(pets);
                }
            }

            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadPets();
                }
            }
        }

        [RishValueType]
        public struct PetsProps
        {
            public RishString searchText;
            public SortType? sortType;
        }

        [RishValueType]
        public struct PetsState
        {
            public RishList<CollectibleInfo> pets;
        }
    }
}