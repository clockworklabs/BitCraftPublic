using System;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class EntityPillarShapingList : RishElement<EntityPillarShapingMaterialsProps>
    {
        protected override Element Render()
        {
            if (!PillarShapingDesc.TryGet(Props.recipeId, out var recipeDesc))
            {
                return Element.Null;
            }

            var materials = new Children();
            foreach (var itemStack in recipeDesc.ConsumedItemStacks)
            {
                materials.Add(itemStack.ItemType switch
                {
                    ItemType.Item => ItemInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                    ItemType.Cargo => CargoInstance.Create(id: itemStack.ItemId, quantity: itemStack.Quantity),
                    _ => throw new ArgumentOutOfRangeException()
                });
            }

            if (recipeDesc.InputCargoId != 0)
            {
                materials.Add(CargoInstance.Create(id: recipeDesc.InputCargoId, quantity: 1));
            }

            var requirements = new RishList<EntityStat>();
            //foreach (var requirement in recipeDesc.RequiredKnowledges)
            //{
            //    var isKnowledge = KnowledgeScrollDesc.TryGetBySecondaryKnowledge(requirement, out var knowledge);
            //    if (isKnowledge)
            //    {
            //        requirements.Add(EntityStat.KnowledgeRequirement(knowledge.Title));
            //    }
            //}
            //requirements.Add(EntityStat.TimeRequirement(recipeDesc.PillarShapingDuration));

            return VStack.Create(
                className: new ClassName
                {
                    "align-self-stretch",
                    "text-center"
                },
                gap: 2,
                children: new Children
                {
                    H6.Create(text: "PillarShaping"),
                    P.Create(text: "The following materials are needed to pave."),
                    Grid.Create(gap: 1, children: materials),
                    EntityStats.Create(stats: requirements)
                });
        }
    }

    [RishValueType]
    public struct EntityPillarShapingMaterialsProps
    {
        public int recipeId;
    }
}