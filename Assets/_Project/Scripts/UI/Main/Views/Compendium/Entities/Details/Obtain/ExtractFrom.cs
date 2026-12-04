using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ExtractFrom : RishElement<ExtractFromProps, ExtractFromState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => !State.isHidden
                ? ExtractContent.Create(
                    entityType: Props.entityType,
                    entityId: Props.entityId,
                    extractionRecipeIds: State.extractionRecipeIds,
                    entityNavigationAction: OnEntityNavigation)
                : Element.Null;

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var isHidden = true;
                    var extractionRecipeIds = new RishList<int>();

                    foreach (var extractionRecipeDesc in ExtractionRecipeDesc.Enumerator)
                    {
                        if (!extractionRecipeDesc.IsVisibleInCompendium()) continue;
                        foreach (var probabilisticItemStack in extractionRecipeDesc.ExtractedItemStacks)
                        {
                            var itemStack = probabilisticItemStack.ItemStack;
                            if (itemStack == null || !itemStack.ContainsEntity(Props.entityType, Props.entityId))
                            {
                                continue;
                            }

                            isHidden = false;

                            extractionRecipeIds.Add(extractionRecipeDesc.Id);

                            break;
                        }
                    }

                    SetIsHidden(isHidden);
                    SetExtractionRecipeIds(extractionRecipeIds);
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct ExtractFromProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ExtractFromState
        {
            public bool isHidden;
            public RishList<int> extractionRecipeIds;
        }
    }
}