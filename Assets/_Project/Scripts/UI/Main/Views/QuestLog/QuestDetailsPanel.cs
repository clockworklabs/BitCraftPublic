using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class QuestDetailsPanel : RishElement<QuestDetailsPanelProps>
        {
            protected override Element Render()
            {
                if (!QuestChainManager.Registry.QuestChains.TryGetValue(Props.selectedQuestId, out var questChain))
                {
                    return ComplexContainer.Create(
                        className: "flex-grow-1",
                        borderDetails: RTLDetails.Complex(),
                        renderContentOverBorder: true
                        );
                }

                var group = questChain.questGroup.obj;

                var titleAndGroup = VStack.Create(
                    gap: 3,
                    className: new ClassName { "pl-6", "pt-6", "questlog-title-pad-right" },
                    children: new Children
                    {
                        group == null ? Element.Null :
                            IconLabel.Create(
                                icon: group.icon.ToString(),
                                iconSize: 3,
                                label: group.groupName,
                                className: new ClassName {"text-azure", "themed"}),
                        H3.Create(text: questChain.QuestChainName, className: new ClassName { "text-azure", "themed" })
                    });

                return ComplexContainer.Create(
                    className: "flex-grow-1",
                    borderDetails: RTLDetails.Complex(),
                    renderContentOverBorder: true,
                    content: VStack.Create(
                        gap: 4,
                        className: "flex-grow-1",
                        children: new Children {
                            QuestStamp.Create(questState: Props.questState),
                            titleAndGroup,
                            InfoAndRewards.Create(selectedQuestId: Props.selectedQuestId, questState: Props.questState)
                        }
                        ));
            }
        }

        [RishValueType]
        public struct QuestDetailsPanelProps
        {
            public int selectedQuestId;
            public QuestStatus questState;
        }
    }
}