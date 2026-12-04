using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class ExtractInto : RishElement<ExtractIntoProps, ExtractIntoState>, IPropsListener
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
                        if (Props.entityType == EntityType.Cargo && extractionRecipeDesc.CargoId != Props.entityId ||
                            Props.entityType == EntityType.Resource &&
                            extractionRecipeDesc.ResourceId != Props.entityId)
                        {
                            continue;
                        }

                        isHidden = false;

                        extractionRecipeIds.Add(extractionRecipeDesc.Id);
                    }

                    SetIsHidden(isHidden);
                    SetExtractionRecipeIds(extractionRecipeIds);
                }
            }

            private void OnEntityNavigation(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct ExtractIntoProps
        {
            public EntityType entityType;
            public int entityId;

            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct ExtractIntoState
        {
            public bool isHidden;
            public RishList<int> extractionRecipeIds;
        }
    }
}