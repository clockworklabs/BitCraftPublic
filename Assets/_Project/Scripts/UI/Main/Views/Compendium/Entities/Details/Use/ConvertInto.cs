using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ConvertInto : RishElement<ConvertIntoProps, ConvertIntoState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render()
            {
                var recipes = new Children();
                foreach (var recipeId in State.itemConversionRecipeDescIds)
                {
                    recipes.Add(ConvertContent.Create(
                        key: (ulong)recipeId,
                        entityType: Props.entityType,
                        entityId: Props.entityId,
                        itemConversionRecipeDescId: recipeId,
                        entityNavigationAction: OnEntityNavigation));
                }
                return VStack.Create(children: recipes);
            }

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var recipeIds = new RishList<int>();
                    foreach (var itemConversionRecipeDesc in ItemConversionRecipeDesc.Enumerator)
                    {
                        if (itemConversionRecipeDesc.InputItems.Any(IsEqualTo))
                        {
                            recipeIds.Add(itemConversionRecipeDesc.Id);
                        }
                    }
                    SetItemConversionRecipeDescIds(recipeIds);
                }
            }

            private bool IsEqualTo(ItemStack stack) => stack.ItemId == Props.entityId && Props.entityType.IsEqualTo(stack.ItemType);

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct ConvertIntoProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ConvertIntoState
        {
            public RishList<int> itemConversionRecipeDescIds;
        }
    }
}