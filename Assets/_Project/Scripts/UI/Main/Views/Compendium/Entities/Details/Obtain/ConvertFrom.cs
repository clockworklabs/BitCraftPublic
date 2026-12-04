using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ConvertFrom : RishElement<ConvertFromProps, ConvertFromState>, IPropsListener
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
                        if (itemConversionRecipeDesc.OutputItem != null && IsEqualTo(itemConversionRecipeDesc.OutputItem))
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
        public struct ConvertFromProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ConvertFromState
        {
            public RishList<int> itemConversionRecipeDescIds;
        }
    }
}