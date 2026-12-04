using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityResourcePlacementList : RishElement<EntityResourcePlacementMaterialsProps>
    {
        protected override Element Render()
        {
            if (!ResourcePlacementRecipeDesc.TryGet(Props.recipeId, out var recipeDesc))
            {
                return Element.Null;
            }

            var materials = new Children();
            foreach (var itemStack in recipeDesc.ConsumedItemStacks)
            {
                materials.Add(itemStack.ItemType switch
                {
                    ItemType.Item => ItemInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity, selectable: Props.selectable, hideOpenInCompendiumInTooltip: Props.selectable, advancedAction: OnItemClicked),
                    ItemType.Cargo => CargoInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity, selectable: Props.selectable, hideOpenInCompendiumInTooltip: Props.selectable, advancedAction: OnItemClicked),
                    _ => throw new ArgumentOutOfRangeException()
                });
            }
            foreach (var itemStack in recipeDesc.ConsumedCargoStacks)
            {
                materials.Add(itemStack.ItemType switch
                {
                    ItemType.Item => ItemInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity, selectable: Props.selectable, hideOpenInCompendiumInTooltip: Props.selectable, advancedAction: OnItemClicked),
                    ItemType.Cargo => CargoInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity, selectable: Props.selectable, hideOpenInCompendiumInTooltip: Props.selectable, advancedAction: OnItemClicked),
                    _ => throw new ArgumentOutOfRangeException()
                });
            }

            var requirements = new RishList<EntityStat>();
            foreach (var requirement in recipeDesc.ToolRequirements)
            {
                requirements.Add(EntityStat.ToolRequirement(requirement.ToolType, requirement.Level));
            }
            requirements.Add(EntityStat.ActionsRequirement(recipeDesc.ActionsRequired));
            requirements.Add(EntityStat.InteriorRequirement(recipeDesc.RequiredInteriorTier));
            requirements.Add(EntityStat.PavingRequirement(recipeDesc.RequiredPavingTier));

            return VStack.Create(
                className: new ClassName
                {
                    "align-self-stretch",
                    "text-center"
                },
                gap: 2,
                children: new Children
                {
                    H6.Create(text: "Planting"),
                    P.Create(text: "After placing the planting site, the following materials will be required."),
                    Grid.Create(gap: 1, children: materials),
                    EntityStats.Create(stats: requirements)
                });
        }

        private void OnItemClicked(ItemType type, int id) => Props.action?.Invoke(type, id);
    }

    [RishValueType]
    public struct EntityResourcePlacementMaterialsProps
    {
        public int recipeId;
        public bool selectable;

        [IgnoreComparison]
        public Action<ItemType, int> action;
    }
}