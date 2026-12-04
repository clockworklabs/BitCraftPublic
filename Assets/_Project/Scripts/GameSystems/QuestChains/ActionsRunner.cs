using System;
using System.Collections.Generic;
using BitCraft.StaticData;
using Object = UnityEngine.Object;

namespace BitCraft.Onboarding.New
{
    public class ActionsRunner : IStageRunner
    {
        public bool IsComplete { get; private set; }
        public ActionSequence ActionSequence { get; private set; }
        public static event Action<string> OnDescriptionChanged;
        public static event Action OnNextAction;

        private QuestChain _parentChain;
        private int _currentAction;

        public ActionsRunner(QuestChain parentChain, ActionSequence actionSequenceTemplate)
        {
            _parentChain = parentChain;
            // Clone to prevent data-persistence across runs (IsComplete was persisting on each AtomicAction).
            ActionSequence = Object.Instantiate(actionSequenceTemplate);
            _currentAction = -1;
            NextAction();
        }

        public void Cleanup()
        {
            // Sometimes when skipping or deactivating chains, we could be in the middle of an action.
            if (_currentAction >= 0 && _currentAction < ActionSequence.onboardingActions.Count)
            {
                ActionSequence.onboardingActions[_currentAction].Cleanup();
            }
            // Little bit hacky, but we only deal with features in onboarding, and skipping stages will trigger this.
            ActionSequence.EnableFeatures();
        }

        public void OnChainTracked(bool tracked) { }

        public void Tick()
        {
            var action = ActionSequence.onboardingActions[_currentAction];

            action.Tick();
            if (action.IsComplete)
            {
                NextAction();
            }
        }

        public AtomicAction GetCurrentAction()
        {
            var actionList = ActionSequence.onboardingActions;

            if (actionList == null || _currentAction < 0 || _currentAction >= actionList.Count)
            {
                return null;
            }

            return actionList[_currentAction];
        }

        public void SetDescription(string description)
        {
            ActionSequence.description.SetRawText(description);
            OnDescriptionChanged?.Invoke(description);
        }

        private void NextAction()
        {
            OnNextAction?.Invoke();
            var actionList = ActionSequence.onboardingActions;

            if (_currentAction >= 0)
            {
                actionList[_currentAction].Cleanup();
            }

            _currentAction++;
            if (actionList == null || actionList.Count <= _currentAction)
            {
                ActionSequence.EnableFeatures();
                IsComplete = true;
                return;
            }

            actionList[_currentAction].Chain = _parentChain;
            actionList[_currentAction].Runner = this;
            actionList[_currentAction].Execute();
        }
    }
}