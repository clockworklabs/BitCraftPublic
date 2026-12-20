using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;

namespace BitCraft.UI.Randy
{
    public partial class OptionsModal
    {
        private partial class QuestView : RishElement<QuestViewProps>
        {
            protected override Element Render()
            {
                var questDesc = SpacetimeService.conn.Db.QuestChainDesc.Id.Find(Props.questChainDescId);
                if (questDesc == null)
                {
                    return Element.Null;
                }

                var questChainState = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                    .Filter(Player.LocalEntityId)
                    .FirstOrDefault(qcs => qcs.QuestChainDescId == Props.questChainDescId);

                var requirements = new Children();
                if (questDesc.Requirements.Count > 0)
                {
                    requirements.Add(H5.Create(text: "Requires:", className: "text-left"));
                }
                foreach (var req in questDesc.Requirements)
                {
                    if (req is not QuestRequirement.QuestChain qc)
                    {
                        continue;
                    }

                    var reqQuestDesc = SpacetimeService.conn.Db.QuestChainDesc.Id.Find(qc.QuestChain_);
                    if (reqQuestDesc == null)
                    {
                        continue;
                    }
                    requirements.Add(P.Create(text: $"Quest Completed: {{0}}|~{reqQuestDesc.Name}", className: "text-left"));
                }

                var rewardsItemsChildren = new Children();
                foreach (var reward in questDesc.Rewards)
                {
                    if (reward is not QuestReward.ItemStack rewardStruct)
                    {
                        continue;
                    }

                    var itemRewardStack = rewardStruct.ItemStack_;
                    switch (itemRewardStack.ItemType)
                    {
                        case ItemType.Item:
                            rewardsItemsChildren.Add(ItemInstance.Create(id: itemRewardStack.ItemId, quantity: itemRewardStack.Quantity));
                            break;
                        case ItemType.Cargo:
                            rewardsItemsChildren.Add(CargoInstance.Create(id: itemRewardStack.ItemId, quantity: itemRewardStack.Quantity));
                            break;
                        default:
                            continue;
                    }
                }
                var rewardsTitle = H5.Create(text: "Rewards:", className: "text-left");
                var rewardsItems = HStack.Create(children: rewardsItemsChildren);
                var rewards = new Children { rewardsTitle, rewardsItems };

                var started = questChainState != null;
                var active = false;//questChainState?.IsActive ?? false;

                var description = "";
                if (QuestChainManager.Registry.QuestChains.TryGetValue(Props.questChainDescId, out var questChain))
                {
                    description = questChain.description ?? "";
                }

                return VStack.Create(
                    gap: 2,
                    children: new Children
                    {
                        H5.Create(text: questDesc.Name, className: "text-center"),
                        P.Create(text: description, className: "text-center"),
                        VStack.Create(children: requirements, gap: 1),
                        questDesc.Rewards.Count > 0 ? VStack.Create(children: rewards, gap: 1) : Element.Null,
                        SmallButton.Create(
                            label: started ? "Resume" : "Start",
                            action: () => SpacetimeService.conn.Reducers.StartQuestChain(Props.questChainDescId),
                            disabled: active)
                    }
                );
            }
        }

        [RishValueType]
        public struct QuestViewProps
        {
            public int questChainDescId;
        }
    }
}