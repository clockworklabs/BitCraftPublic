using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesModal
    {
        public partial class DeployablesTab : RishElement<NoProps, DeployablesGroupState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate += VaultState_OnUpdate;
                Setup(VaultState.Get(Player.LocalEntityId));
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.VaultState.OnUpdate -= VaultState_OnUpdate;
            }

            protected override Element Render() => VStack.Create(
                className: "flex-grow-1",
                gap: 2,
                children: new Children
                {
                    TextInput.Create(displayValue: "Search", displayValueIsPlaceholder: true, value: State.searchString, onChange: Sappy.OnSearchChanged),
                    State.children.Count > 0
                        ? GridScrollView.Create(className: "flex-grow-1", elementsPerRow: 2, gap: 2, children: State.children)
                        : Empty.Create(className: "flex-grow-1", text: "You have no abilities in this group")
                });

            private void VaultState_OnUpdate(EventContext context, VaultState oldRow, VaultState newRow)
            {
                if (newRow.EntityId != Player.LocalEntityId) return;

                Setup(newRow);
            }

            private void Setup(VaultState state)
            {
                using (ManagedContext.New())
                {
                    var children = new Children();

                    for (var i = 0; i < state.Collectibles.Count; i++)
                    {
                        var collectibleId = state.Collectibles[i].Id;
                        var collectibleDesc = CollectibleDesc.Get(collectibleId);

                        if (collectibleDesc.CollectibleType != CollectibleType.Deployable) continue;

                        children.Add(AbilitiesModal.AbilityItem.Create(searchString: State.searchString, desc: new AbilityDesc
                        {
                            type = AbilityTypeEnum.DeployableToggle,
                            targetId = collectibleId
                        }));
                    }

                    SetChildren(children);
                }
            }

            [SapTarget]
            private void OnSearchChanged(string value)
            {
                SetSearchString(value);
                Setup(VaultState.Get(Player.LocalEntityId));
            }
        }

        [RishValueType]
        public struct DeployablesGroupState
        {
            public Children children;
            public RishString searchString;
        }
    }
}