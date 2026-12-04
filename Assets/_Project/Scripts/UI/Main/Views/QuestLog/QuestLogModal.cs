using System;
using System.Linq;
using BitCraft.Spacetime;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class QuestLogModal : RishElement<QuestLogModalProps, QuestLogModalState>, IPropsListener
    {
        public enum Tabs { Available, Locked, Completed, Count }

        void IPropsListener.PropsDidChange()
        {
            SetExternalQuestId(Props.externalQuestId);
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render()
        {
            return UniqueModal.Create(
                type: ModalType.QuestLog,
                size: Modal.Size.XXXXL,
                className: "questlog-modal",
                content: Content.Create(selectedQuestId: State.externalQuestId, externalNavigationTimestamp: Props.externalNavigationTimestamp));
        }

        private static QuestStatus GetQuestStatus(int questDescId)
        {
            var questChainDesc = SpacetimeService.conn.Db.QuestChainDesc.Id.Find(questDescId);
            if (questChainDesc == null)
            {
                return default;
            }
            return questChainDesc.GetStatus();
        }
    }

    [RishValueType]
    public struct QuestLogModalProps
    {
        public int externalQuestId;
        public float externalNavigationTimestamp; // Hacky, but solves the problem of clicking a hyperlink, navigating to a new tab, then clicking the same hyperlink again (which wouldn't be a prop change)
    }

    [RishValueType]
    public struct QuestLogModalState
    {
        public int externalQuestId;
    }
}