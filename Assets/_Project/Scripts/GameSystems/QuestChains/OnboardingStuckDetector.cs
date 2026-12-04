using System;
using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OnboardingStuckDetector
    {
        public static event Action OnShowRequested;
        public static event Action OnHideRequested;

        private bool _active;
        private const float StuckDetectionTime = 600;
        private float _timeSinceProgress;

        public OnboardingStuckDetector()
        {
            QuestChainManager.OnQuestChainManagerUpdate += OnQuestChainManagerUpdate;
            ActionsRunner.OnNextAction += OnNextAction;
            QuestRunner.OnQuestTasksUpdated += OnQuestTasksUpdate;
        }

        public static void ShowPopup()
        {
            OnShowRequested?.Invoke();
        }

        private void OnQuestTasksUpdate(List<OnboardingQuestTask> obj)
        {
            _timeSinceProgress = 0;
        }

        private void OnNextAction()
        {
            _timeSinceProgress = 0;
        }

        private void OnQuestChainManagerUpdate()
        {
            var shouldBeActive = QuestChainManager.Instance.ActiveChains.FirstOrDefault()?.Chain.id == 1;
            if (shouldBeActive != _active)
            {
                _active = shouldBeActive;
                _timeSinceProgress = 0;
            }

            if (_active)
            {
                _timeSinceProgress = 0;
            }
        }

        public void Tick()
        {
            if (!_active)
            {
                return;
            }

            _timeSinceProgress += Time.deltaTime;
            if (_timeSinceProgress >= StuckDetectionTime)
            {
                _timeSinceProgress = 0;
                OnShowRequested?.Invoke();
            }
        }
    }
}