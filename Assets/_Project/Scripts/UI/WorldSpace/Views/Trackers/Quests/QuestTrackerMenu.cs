using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy.WorldSpace
{
    public partial class QuestTrackerMenu : RishElement<QuestTrackerMenuProps, QuestTrackerMenuState>, IPropsListener
    {
        void IPropsListener.PropsDidChange()
        {
            var manager = QuestChainManager.Instance;
            if (manager == null || !QuestTrackedEntities.TrackedEntities.TryGetValue(Props.targetEntityId, out var registeredTarget))
            {
                SetQuestStateId(0);
                return;
            }

            var chain = manager.ActiveChains.FirstOrDefault(candidate =>
                                                                candidate.CurrentStageRunner is QuestRunner { TrackingMarkerActive: true } runner &&
                                                                runner.Quest.tracker?.TrackedTarget is QuestTrackTarget target && target.Equals(registeredTarget));

            var questState = chain == null
                ? null
                : SpacetimeService.conn.Db.QuestChainState.PlayerEntityId
                    .Filter(Player.LocalEntityId)
                    .FirstOrDefault(row => row.QuestChainDescId == chain.Chain.id && row.Tracked && !row.Completed);
            SetQuestName(chain?.Chain.QuestChainName);
            SetQuestStateId(questState?.EntityId ?? 0);
        }

        void IPropsListener.PropsWillChange() { }

        protected override Element Render() => State.questStateId != 0
            ? VStack.Create(
                className: "quest-tracking-menu",
                gap: 1,
                children: new Children
                {
                    H6.Create(
                        className: "text-center",
                        text: State.questName),
                    QuestItemContent.Create(entityId: State.questStateId),
                    SmallButton.Create(
                        type: SmallButton.Type.Secondary,
                        label: "See details",
                        action: Sappy.OpenQuestLog),
                    SmallButton.Create(
                        type: SmallButton.Type.Secondary,
                        label: "Untrack",
                        action: Sappy.Untrack)
                })
            : Element.Null;

        [SapTarget]
        private void OpenQuestLog()
        {
            var questState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(State.questStateId);
            if (questState == null) return;

            CameraController.Instance.GoToWorld();
            UIState.Open(ModalType.QuestLog, new QuestLogModalProps
            {
                externalQuestId = questState.QuestChainDescId,
                externalNavigationTimestamp = Time.time
            });
        }

        [SapTarget]
        private void Untrack()
        {
            var questState = SpacetimeService.conn.Db.QuestChainState.EntityId.Find(State.questStateId);
            if (questState is { Tracked: true, Completed: false })
            {
                SpacetimeService.conn.Reducers.SetQuestTracked(questState.QuestChainDescId, false);
            }
        }
    }

    [RishValueType]
    public struct QuestTrackerMenuProps
    {
        public ulong targetEntityId;
    }

    [RishValueType]
    public struct QuestTrackerMenuState
    {
        public ulong questStateId;
        public RishString questName;
    }
}