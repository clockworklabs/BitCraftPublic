using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class Emotes : RishElement<EmotesProps, EmotesState>, IMountingListener, IPropsListener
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
                LoadPremiumItems();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => CollectiblesGrid.Create(key: 1001, collectibles: State.premiumItems);

            private void LoadPremiumItems()
            {
                using (ManagedContext.New())
                {
                    var premiumItems = new RishList<CollectibleInfo>();

                    for (var i = 0; i < Player.Local.Vault.Collectibles.Count; i++)
                    {
                        var collectible = Player.Local.Vault.Collectibles[i];
                        var collectibleDesc = CollectibleDesc.Get(collectible.Id);

                        if (collectibleDesc.CollectibleType != CollectibleType.Emote)
                        {
                            continue;
                        }

                        // Throw emotes (e.g. Throw Snowball) are played by throwing the item, not from the emote list.
                        if (EmoteDesc.TryGetFromCollectible(collectibleDesc.Id, out var emoteDesc)
                            && FoodDesc.TryGetThrowableForEmote(emoteDesc.Id, out _))
                        {
                            continue;
                        }

                        if (!LocalizedSearch.Matches(collectibleDesc.Name, Props.searchText))
                        {
                            continue;
                        }

                        premiumItems.Add(new CollectibleInfo
                        {
                            index = i,
                            id = collectible.Id,
                            isActivated = collectible.Activated,
                            quantity = collectible.Count
                        });
                    }

                    if (Props.sortType.HasValue)
                    {
                        premiumItems.Sort(Props.sortType.Value);
                    }

                    SetPremiumItems(premiumItems);
                }
            }

            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadPremiumItems();
                }
            }
        }

        [RishValueType]
        public struct EmotesProps
        {
            public RishString searchText;
            public SortType? sortType;
        }

        [RishValueType]
        public struct EmotesState
        {
            public RishList<CollectibleInfo> premiumItems;
        }
    }
}