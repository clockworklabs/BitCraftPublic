using BitCraft.Spacetime;
using RishUI;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class NewBuildingRecipe : RishElement<NewBuildingRecipeProps>
        {
            protected override Element Render()
            {
                if (!ConstructionRecipeDesc.TryGet(Props.recipeId, out var recipeDesc) || !BuildingDesc.TryGet(recipeDesc.BuildingDescriptionId, out var buildingDesc))
                {
                    return Element.Null;
                }

                return NewRecipe.Create(
                    tagIcon: BasicIcons.House,
                    tagTitle: "New Building Recipe",
                    index: Props.index,
                    total: Props.total,
                    tier: buildingDesc.Level,
                    spriteAddress: buildingDesc.IconAssetName,
                    title: buildingDesc.Name,
                    action: Sappy.OpenCompendium,
                    description: "View Compendium <style=inline-icon-2></style>"); // TODO: We should use the Icons static class
            }

            [SapTarget]
            private void OpenCompendium()
            {
                if (!ConstructionRecipeDesc.TryGet(Props.recipeId, out var recipeDesc))
                {
                    return;
                }

                UIState.Open(ModalType.Compendium, new CompendiumModalProps
                {
                    initialTab = CompendiumModal.Tab.Structures,
                    initialSelectedEntityId = recipeDesc.BuildingDescriptionId
                });
            }
        }

        [RishValueType]
        public struct NewBuildingRecipeProps
        {
            public int recipeId;
            public int index;
            public int total;
        }
    }
}