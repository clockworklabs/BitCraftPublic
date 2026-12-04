using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityConstructionList : RishElement<EntityConstructionMaterialsProps>
    {
        protected override Element Render()
        {
            if (!ConstructionRecipeDesc.TryGet(Props.recipeId, out var recipeDesc)) return Element.Null;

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

            // NOTE: Temporary workaround. To show shard requirements from the vault we instead show a shard item
            // that currently is unobtainable in game.
            if (recipeDesc.ConsumedShards > 0)
            {
                materials.Add(EntityFrame.Create(
                    size: EntityFrame.Size.Small,
                    iconSpriteAddress: ItemDesc.EmpireCurrencySpriteAddress,
                    quantity: recipeDesc.ConsumedShards,
                    rarity: Rarity.Common()));
            }

            var requirements = new RishList<EntityStat>();
            foreach (var requirement in recipeDesc.ToolRequirements)
            {
                requirements.Add(EntityStat.ToolRequirement(requirement.ToolType, requirement.Level));
            }
            requirements.Add(EntityStat.ActionsRequirement(recipeDesc.ActionsRequired));
            //foreach (var requirement in recipeDesc.RequiredKnowledges)
            //{
            //    var isKnowledge = KnowledgeScrollDesc.TryGetBySecondaryKnowledge(requirement, out var knowledge);
            //    if (isKnowledge)
            //    {
            //        requirements.Add(EntityStat.KnowledgeRequirement(knowledge.Title));
            //    }
            //}
            requirements.Add(EntityStat.InteriorRequirement(recipeDesc.RequiredInteriorTier));
            requirements.Add(EntityStat.PavingRequirement(recipeDesc.RequiredPavingTier));
            foreach (var id in recipeDesc.RequiredClaimTechIds)
            {
                requirements.Add(EntityStat.ClaimTechRequirement(id));
            }

            return VStack.Create(
                className: new ClassName
                {
                    "align-self-stretch",
                    "text-center"
                },
                gap: 2,
                children: new Children
                {
                    H6.Create(text: "Construction"),
                    P.Create(text: "After placing the construction site, the following materials will be required."),
                    Grid.Create(gap: 1, children: materials),
                    EntityStats.Create(stats: requirements)
                });
        }

        private void OnItemClicked(ItemType type, int id) => Props.action?.Invoke(type, id);
    }

    [RishValueType]
    public struct EntityConstructionMaterialsProps
    {
        public int recipeId;
        public bool selectable;

        [IgnoreComparison]
        public Action<ItemType, int> action;
    }
}