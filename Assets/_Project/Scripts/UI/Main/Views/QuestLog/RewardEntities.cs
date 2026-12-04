using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class RewardEntities : RishElement<RewardEntitiesProps>
        {
            protected override Element Render()
            {
                var rewardEntities = new Children();
                foreach (var reward in Props.rewards)
                {
                    switch (reward)
                    {
                        case QuestReward.ItemStack stackReward:
                            {
                                var stack = stackReward.ItemStack_;
                                switch (stack.ItemType)
                                {
                                    case ItemType.Item:
                                        rewardEntities.Add(ItemInstance.Create(
                                            id: stack.ItemId,
                                            quantity: stack.Quantity));
                                        break;
                                    case ItemType.Cargo:
                                        rewardEntities.Add(CargoInstance.Create(
                                            id: stack.ItemId,
                                            quantity: stack.Quantity));
                                        break;
                                    default:
                                        continue;
                                }

                                break;
                            }

                        case QuestReward.Experience exp:
                            {
                                var expQuantity = Mathf.RoundToInt(exp.Experience_.Quantity);
                                rewardEntities.Add(ExperienceInstance.Create(
                                    skillId: exp.Experience_.SkillId,
                                    quantity: expQuantity));
                                break;
                            }
                    }
                }
                return HStack.Create(gap: 1, children: rewardEntities);
            }
        }

        [RishValueType]
        public struct RewardEntitiesProps
        {
            public List<QuestReward> rewards;
        }
    }
}