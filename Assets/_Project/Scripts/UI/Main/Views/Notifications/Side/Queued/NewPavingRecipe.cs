using BitCraft.Spacetime;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class NewPavingRecipe : RishElement<NewPavingRecipeProps>
        {
            protected override Element Render()
            {
                if (!PavingTileDesc.TryGet(Props.recipeId, out var pavingDesc))
                {
                    return Element.Null;
                }

                return NewRecipe.Create(
                    tagIcon: BasicIcons.House,
                    tagTitle: "New Paving Recipe",
                    index: Props.index,
                    total: Props.total,
                    tier: pavingDesc.Tier,
                    spriteAddress: pavingDesc.IconAddress,
                    title: pavingDesc.Name,
                    action: Sappy.OpenCompendium,
                    description: "View Compendium <style=inline-icon-2></style>"); // TODO: We should use the Icons static class
            }

            [SapTarget]
            private void OpenCompendium()
            {
#if !BITCRAFT_PRODUCTION
                Debug.Log("Paving compendium not implemented yet");
#endif
                // UIState.Open(ModalType.Compendium,
                //     new CompendiumModalProps
                //     {
                //         initialTab = CompendiumModal.Tab.Paving,
                //         initialSelectedEntityId = Props.recipeId
                //     });
            }
        }

        [RishValueType]
        public struct NewPavingRecipeProps
        {
            public int recipeId;
            public int index;
            public int total;
        }
    }
}