using BitCraft.Spacetime;
using RishUI;
using Sappy;


namespace BitCraft.UI.Randy
{
    public partial class QueuedNotifications
    {
        public partial class NewCraftingRecipe : RishElement<NewCraftingRecipeProps>
        {
            protected override Element Render()
            {
                if (!CraftingRecipeDesc.TryGet(Props.recipeId, out var recipeDesc)) return Element.Null;

                var craftedStack = recipeDesc.CraftedItemStacks?[0];
                if (craftedStack == null) return Element.Null;

                string spriteAddress;
                int tier;
                string title;
                if (craftedStack.ItemType == ItemType.Item)
                {
                    if (!ItemDesc.TryGet(craftedStack.ItemId, out var itemDesc))
                    {
                        return Element.Null;
                    }

                    spriteAddress = itemDesc.GetSpriteAddress(craftedStack.Quantity);
                    tier = itemDesc.Tier;
                    title = itemDesc.Name;
                }
                else
                {
                    if (!CargoDesc.TryGet(craftedStack.ItemId, out var cargoDesc))
                    {
                        return Element.Null;
                    }

                    spriteAddress = cargoDesc.IconAssetName;
                    tier = cargoDesc.Tier;
                    title = cargoDesc.Name;
                }

                return NewRecipe.Create(
                    tagIcon: BasicIcons.Durability,
                    tagTitle: "New Crafting Recipe",
                    index: Props.index,
                    total: Props.total,
                    tier: tier,
                    spriteAddress: spriteAddress,
                    title: title,
                    action: Sappy.OpenCompendium,
                    description: "View Compendium <style=inline-icon-2></style>"); // TODO: We should use the Icons static class
            }

            [SapTarget]
            private void OpenCompendium()
            {
                if (!CraftingRecipeDesc.TryGet(Props.recipeId, out var recipeDesc))
                {
                    return;
                }

                var craftedStack = recipeDesc.CraftedItemStacks?[0];
                if (craftedStack == null)
                {
                    return;
                }

                UIState.Open(ModalType.Compendium, new CompendiumModalProps
                {
                    initialTab = craftedStack.ItemType == ItemType.Item ? CompendiumModal.Tab.Items : CompendiumModal.Tab.Cargo,
                    initialSelectedEntityId = craftedStack.ItemId
                });
            }
        }

        [RishValueType]
        public struct NewCraftingRecipeProps
        {
            public int recipeId;
            public int index;
            public int total;
        }
    }
}