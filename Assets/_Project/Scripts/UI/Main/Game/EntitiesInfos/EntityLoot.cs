using System;
using BitCraft.Spacetime;
using C5;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityLoot : RishElement<EntityLootProps>
    {
        protected override Element Render()
        {
            if (!ExtractionRecipeDesc.TryGet(Props.recipeId, out var recipeDesc))
            {
                return Element.Null;
            }

            HashSet<int> itemSet = new HashSet<int>();
            HashSet<int> cargoSet = new HashSet<int>();


            foreach (var probabilisticItemStack in recipeDesc.ExtractedItemStacks)
            {
                var itemStack = probabilisticItemStack.ItemStack;
                if (itemStack.ItemType == ItemType.Item)
                {
                    itemSet.Add(itemStack.ItemId);
                }
                else
                {
                    cargoSet.Add(itemStack.ItemId);
                }
            }
            if (!Props.isCargo) // If not cargo also check the loot from destroying the resource
            {
                ResourceDesc.TryGet(recipeDesc.ResourceId, out var resource);
                foreach (var destroy in resource.OnDestroyYield)
                {
                    if (destroy.ItemType == ItemType.Item)
                    {
                        itemSet.Add(destroy.ItemId);
                    }
                    else
                    {
                        cargoSet.Add(destroy.ItemId);
                    }
                }
            }

            var loot = new Children();
            foreach (var itemId in itemSet)
            {
                loot.Add(ItemConcept.Create(
                    id: itemId,
                    showItemList: true,
                    selectable: Props.selectable,
                    advancedAction: OnItemClicked));
            }
            foreach (var cargoId in cargoSet)
            {
                loot.Add(CargoConcept.Create(
                             id: cargoId,
                             selectable: Props.selectable,
                             advancedAction: OnItemClicked));
            }

            var requirements = new RishList<EntityStat>();
            foreach (var requirement in recipeDesc.ToolRequirements)
            {
                requirements.Add(EntityStat.ToolRequirement(requirement.ToolType, requirement.Level));
            }
            foreach (var requirement in recipeDesc.LevelRequirements)
            {
                requirements.Add(EntityStat.LevelRequirement(requirement.SkillId, requirement.Level));
            }
            //foreach (var requirement in recipeDesc.RequiredKnowledges)
            //{
            //    var isKnowledge = KnowledgeScrollDesc.TryGetBySecondaryKnowledge(requirement, out var knowledge);
            //    if (isKnowledge)
            //    {
            //        requirements.Add(EntityStat.KnowledgeRequirement(knowledge.Title));
            //    }
            //}
            //requirements.Add(EntityStat.TimeRequirement(recipeDesc.TimeRequirement));
            //requirements.Add(EntityStat.StaminaRequirement(recipeDesc.StaminaRequirement));

            return VStack.Create(
                className: new ClassName
                {
                    "align-self-stretch",
                    "text-center"
                },
                gap: 2,
                children: new Children
                {
                    H6.Create(text: "Possible Loot"),
                    Grid.Create(gap: 1, children: loot),
                    EntityStats.Create(stats: requirements)
                });
        }

        private void OnItemClicked(ItemType itemType, int itemId) => Props.action?.Invoke(itemType, itemId);
    }

    [RishValueType]
    public struct EntityLootProps
    {
        public int recipeId;
        public bool isCargo;
        public bool selectable;

        [IgnoreComparison]
        public Action<ItemType, int> action; //Needed for compendium navigation
    }
}