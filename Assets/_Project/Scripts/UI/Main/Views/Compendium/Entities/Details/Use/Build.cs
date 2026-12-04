using System;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class CompendiumModal
    {
        private partial class Build : RishElement<BuildProps, BuildState>, IPropsListener
        {
            void IPropsListener.PropsDidChange()
            {
                InitState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => !State.isHidden
                ? EntityDetailPanel.Create(
                    title: "Build",
                    children: Grid.Create(
                            gap: 1,
                            alignment: Grid.Alignment.Left,
                            children: State.buildings))
                : Element.Null;

            private void InitState()
            {
                using (ManagedContext.New())
                {
                    var isHidden = true;
                    var buildings = new Children();

                    foreach (var constructionRecipeDesc in ConstructionRecipeDesc.Enumerator)
                    {
                        if (!constructionRecipeDesc.IsVisibleInCompendium()) continue;
                        var inputItemStacks = Props.entityType switch
                        {
                            EntityType.Item => constructionRecipeDesc.ConsumedItemStacks,
                            EntityType.Cargo => constructionRecipeDesc.ConsumedCargoStacks,
                            _ => throw new ArgumentOutOfRangeException()
                        };

                        foreach (var inputItemStack in inputItemStacks)
                        {
                            if (Props.entityId != inputItemStack.ItemId ||
                                !Props.entityType.IsEqualTo(inputItemStack.ItemType))
                            {
                                continue;
                            }

                            isHidden = false;

                            buildings.Add(EntityConcept.Create(
                                type: EntityType.Building,
                                id: constructionRecipeDesc.BuildingDescriptionId,
                                clickAction: OnEntityClicked));
                            break;
                        }
                    }

                    SetIsHidden(isHidden);
                    SetBuildings(buildings);
                }
            }

            private void OnEntityClicked(EntityType entityType, int entityId) => Props.entityNavigationAction?.Invoke(entityType, entityId);
        }

        [RishValueType]
        public struct BuildProps
        {
            public EntityType entityType;
            public int entityId;


            [IgnoreComparison]
            public Action<EntityType, int> entityNavigationAction;
        }

        [RishValueType]
        public struct BuildState
        {
            public bool isHidden;
            public Children buildings;
        }
    }
}