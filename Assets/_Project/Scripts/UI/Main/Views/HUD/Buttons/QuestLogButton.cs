using System.Linq;
using BitCraft.Onboarding.New;
using BitCraft.Spacetime;
using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class HUD
    {
        private partial class QuestLogButton : RishElement<NoProps, QuestLogButtonButtonState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnUpdate += QuestChainStateOnUpdate;
                SetupState();
            }

            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.conn.Db.QuestChainState.OnUpdate -= QuestChainStateOnUpdate;
            }

            protected override Element Render()
            {
                return ModalHUDButton.Create(
                    modal: ModalType.QuestLog,
                    pipCounter: State.pipCount,
                    requiredOnboardingFeature: OnboardingFeatures.Feature.CompendiumWindow,
                    modalProps: new QuestLogModalProps { externalQuestId = State.currentQuestId, externalNavigationTimestamp = Time.time });
            }

            private void SetupState()
            {
                var readyToHandInCount = SpacetimeService.conn.Db.QuestChainDesc
                    .Iter()
                    .Count(q => q.GetStatus() == QuestStatus.TurnIn);

                SetPipCount(readyToHandInCount);
            }

            private void QuestChainStateOnUpdate(EventContext context, QuestChainState oldrow, QuestChainState newrow)
            {
                if (newrow.PlayerEntityId == Player.LocalEntityId)
                {
                    SetupState();
                }
            }
        }

        [RishValueType]
        public struct QuestLogButtonButtonState
        {
            public int pipCount;
            public int currentQuestId;
        }
    }
}