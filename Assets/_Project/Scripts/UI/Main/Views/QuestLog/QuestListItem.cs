using System;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal
    {
        public partial class QuestListItem : RishElement<QuestListItemProps>
        {
            protected override Element Render()
            {
                if (!QuestChainManager.Registry.QuestChains.TryGetValue(Props.questData.Id, out var quest))
                {
                    return Element.Null;
                }

                var questInfo = QuestChainState.CountQuestsComplete(Props.questData.Id);
                var titleStack = HStack.Create(
                    gap: 2,
                    className: "align-items-center",
                    children: new Children
                    {
                        quest.questGroup.obj == null ? Element.Null :
                            Icon.Create(size: 3, symbol: quest.questGroup.obj.icon.ToString() ),
                        H5.Create(className: Props.questData.IsRecommended
                                ? new ClassName {"themed", "text-gold", "dm-text-yellow"}
                                : new ClassName {"text-azure", "themed"},
                            text: $"{{0}} ({{1}}/{{2}})|~{quest.QuestChainName}|~{questInfo.complete}|~{questInfo.totalQuests}")
                    });

                return Div.Create(
                    children: new Children
                    {
                        InteractableSimpleContainer.Create(
                            content: Square.Create(
                                className: new ClassName {"themed", Props.selected ? "tint-azure--20" : "tint-azure--00"},
                                children: new Children
                                {
                                    Props.questData.IsRecommended
                                        ? Square.Create(
                                            radius: 2,
                                            outline: true,
                                            className: new ClassName {"absolute-fill", "themed", "tint-gold", "dm-tint-yellow"})
                                        : Element.Null,
                                    VStack.Create(
                                        gap: 3,
                                        className: new ClassName {"p-3", "pt-4"},
                                        children: new Children
                                        {
                                            titleStack,
                                            P.Create(
                                                className: Props.questData.IsRecommended ? new ClassName {"themed", "text-gold", "dm-text-yellow"} : default(ClassName),
                                                text: string.IsNullOrEmpty(quest.shortDescription) ? quest.description : quest.shortDescription)
                                        })
                                }),
                            action: Sappy.OnClicked),
                        Badge.Create(
                            questState: Props.questData.State,
                            isSecret: quest.isSecret,
                            isRecommended: Props.questData.IsRecommended,
                            isTracked: Props.questData.IsTracked)
                    });
            }

            [SapTarget]
            private void OnClicked() => Props.onItemSelected?.Invoke(Props.questData.Id);
        }

        [RishValueType]
        public struct QuestListItemProps
        {
            public QuestData questData;
            public bool selected;

            [IgnoreComparison]
            public Action<int> onItemSelected;
        }
    }
}