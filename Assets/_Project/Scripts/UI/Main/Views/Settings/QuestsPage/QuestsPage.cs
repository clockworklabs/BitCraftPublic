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
        private partial class QuestsPage : RishElement<NoProps, OnboardingPageState>, IMountingListener, IPropsListener
        {
            void IMountingListener.ElementDidMount()
            {
                QuestRunner.OnQuestTasksUpdated += QuestTaskManagerOnQuestTasksUpdated;
            }
            void IMountingListener.ElementWillUnmount()
            {
                QuestRunner.OnQuestTasksUpdated -= QuestTaskManagerOnQuestTasksUpdated;
            }

            void IPropsListener.PropsDidChange()
            {
                SetupState();
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render()
            {
                var availableQuestButtons = new Children();
                var unavailableQuestButtons = new Children();
                var completedQuestButtons = new Children();

                var chainStates = SpacetimeService.conn.Db.QuestChainState.PlayerEntityId.Filter(Player.LocalEntityId).ToDictionary(ch => ch.QuestChainDescId);
                foreach (var chainDesc in SpacetimeService.conn.Db.QuestChainDesc.Iter().Where(qc => !qc.IsHint))
                {
                    chainStates.TryGetValue(chainDesc.Id, out var chainState);

                    var available = chainDesc.RequirementsMet();
                    var completed = chainState?.Completed ?? false;

                    var button = SmallButton.Create(
                            label: chainDesc.Name,
                            action: () => SetSelectedQuestChainId(chainDesc.Id),
                            className: available ? null : "text-red",
                            disabled: completed);

                    if (completed)
                    {
                        completedQuestButtons.Add(button);
                        continue;
                    }
                    if (available)
                    {
                        availableQuestButtons.Add(button);
                        continue;
                    }
                    unavailableQuestButtons.Add(button);
                }

                // Just make it a stack for now - tempy temp
                var questsScrollView = VStack.Create(
                    gap: 2,
                    children: new Children { availableQuestButtons, unavailableQuestButtons, completedQuestButtons });

                return VStack.Create(
                    gap: 4,
                    children: new Children
                    {
                        H5.Create(text: "Quests"),
                        HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                questsScrollView,
                                QuestView.Create(State.selectedQuestChainId)
                            }),
                    });
            }

            private void SetupState()
            {
                // SetActiveQuestChainName(QuestChainManager.Instance.ActiveChains != null ? QuestChainManager.Instance.ActiveChains.Chain.QuestChainName : string.Empty);
            }

            private void OnboardingManager_OnStateChanged()
            {
                SetupState();
            }


            private void QuestTaskManagerOnQuestTasksUpdated(List<OnboardingQuestTask> tasks)
            {
                SetupState();
            }

            //             private static void OnResetTutorialButtonClicked()
            //             {
            //                 using (ManagedContext.New())
            //                 {
            //                     UIState.ShowTakeover(new SimpleTakeover
            //                     {
            //                         title = "Reset tutorial",
            //                         message = "Are you sure you want to restart the tutorial? You will need to restart the game.",
            //                         showCancel = true,
            // #if !UNITY_STANDALONE_OSX
            //                         submitText = "Restart",
            // #else
            //                 submitText = "Exit",
            // #endif
            //                         submitAction = () =>
            //                         {
            //                             QuestChainManager.Instance.ResetOnboarding();
            //                             GameInitializer.Shared.RestartApp();
            //                         }
            //                     });
            //                 }
            //             }
        }

        [RishValueType]
        public struct OnboardingPageState
        {
            public RishString activeQuestChainName;
            public int selectedQuestChainId;
        }
    }
}