using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class InfoAndRewards : RishElement<InfoAndRewardsProps>
        {
            protected override Element Render()
            {
                if (!QuestChainManager.Registry.QuestChains.TryGetValue(Props.selectedQuestId, out var questChain))
                {
                    return Element.Null;
                }

                return VStack.Create(
                    gap: 0,
                    className: "flex-grow-1",
                    children: new Children
                    {
                        Info.Create(selectedQuestId: Props.selectedQuestId, questState: Props.questState),
                        RewardsPanel.Create(selectedQuestId: Props.selectedQuestId, questState: Props.questState)
                    });
            }
        }

        [RishValueType]
        public struct InfoAndRewardsProps
        {
            public int selectedQuestId;
            public QuestStatus questState;
        }
    }
}