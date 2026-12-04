using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class AbilitiesGeneralTab
    {
        public partial class PetsGroup : RishElement<NoProps, PetsGroupState>, IMountingListener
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

            protected override Element Render() => AbilitiesModal.Group.Create(
                title: "Pets",
                children: State.children);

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

                        if (collectibleDesc.CollectibleType != CollectibleType.Pet) continue;

                        children.Add(AbilitiesModal.AbilityItem.Create(desc: new AbilityDesc { type = AbilityTypeEnum.Eat, targetId = collectibleId }));
                    }

                    SetChildren(children);
                }
            }
        }

        [RishValueType]
        public struct PetsGroupState
        {
            public Children children;
        }
    }
}