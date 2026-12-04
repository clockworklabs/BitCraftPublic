using BitCraft.Internationalization;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class VaultModal
    {
        private partial class Deployables : RishElement<DeployablesProps, DeployablesState>, IMountingListener, IPropsListener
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
                LoadDeployables();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => CollectiblesGrid.Create(
                key: 1000 + (Props.filterType.HasValue ? (ulong)Props.filterType.Value : 0),
                collectibles: State.deployables);

            private void LoadDeployables()
            {
                using (ManagedContext.New())
                {
                    var deployables = new RishList<CollectibleInfo>();

                    for (var i = 0; i < Player.Local.Vault.Collectibles.Count; i++)
                    {
                        var collectible = Player.Local.Vault.Collectibles[i];
                        var collectibleDesc = CollectibleDesc.Get(collectible.Id);

                        if (collectibleDesc.CollectibleType != CollectibleType.Deployable)
                        {
                            continue;
                        }

                        if (Props.filterType.HasValue)
                        {
                            var deployableDesc = DeployableDesc.GetFromCollectible(collectibleDesc.Id);

                            if (deployableDesc.DeployableType != Props.filterType.Value)
                            {
                                continue;
                            }
                        }

                        if (!LocalizedSearch.Matches(collectibleDesc.Name, Props.searchText))
                        {
                            continue;
                        }

                        deployables.Add(new CollectibleInfo
                        {
                            index = i,
                            id = collectible.Id,
                            isActivated = collectible.Activated,
                            quantity = collectible.Count
                        });
                    }

                    if (Props.sortType.HasValue)
                    {
                        deployables.Sort(Props.sortType.Value);
                    }

                    SetDeployables(deployables);
                }
            }

            private void VaultState_OnUpdate(EventContext dbEvent, VaultState oldValue, VaultState newValue)
            {
                if (newValue.EntityId == Player.LocalEntityId)
                {
                    LoadDeployables();
                }
            }
        }

        [RishValueType]
        public struct DeployablesProps
        {
            public RishString searchText;
            public SortType? sortType;
            public DeployableType? filterType;
        }

        [RishValueType]
        public struct DeployablesState
        {
            public RishList<CollectibleInfo> deployables;
        }
    }
}