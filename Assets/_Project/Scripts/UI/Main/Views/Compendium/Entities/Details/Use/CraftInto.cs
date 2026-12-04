using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class CraftInto : RishElement<CraftIntoProps, CraftIntoState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => !State.isHidden
                ? CraftContent.Create(
                    entityType: Props.entityType,
                    entityId: Props.entityId,
                    craftingRecipeIds: State.craftingRecipeIds,
                    entityNavigationAction: OnEntityNavigation)
                : Element.Null;

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var isHidden = true;
                    var craftingRecipeIds = new RishList<int>();

                    foreach (var craftingRecipeDesc in CraftingRecipeDesc.Enumerator)
                    {
                        if (!craftingRecipeDesc.IsVisibleInCompendium()) continue;
                        foreach (var itemStack in craftingRecipeDesc.ConsumedItemStacks)
                        {
                            if (Props.entityId != itemStack.ItemId || !Props.entityType.IsEqualTo(itemStack.ItemType))
                            {
                                continue;
                            }

                            isHidden = false;

                            craftingRecipeIds.Add(craftingRecipeDesc.Id);

                            break;
                        }
                    }

                    SetIsHidden(isHidden);
                    SetCraftingRecipeIds(craftingRecipeIds);
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct CraftIntoProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct CraftIntoState
        {
            public bool isHidden;
            public RishList<int> craftingRecipeIds;
        }
    }
}