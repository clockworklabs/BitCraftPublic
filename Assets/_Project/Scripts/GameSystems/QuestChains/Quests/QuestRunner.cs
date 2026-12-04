using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Spacetime;
using BitCraft.StaticData;
using SpacetimeDB;
using UnityEngine;
using Object = UnityEngine.Object;

namespace BitCraft.Onboarding.New
{
    public class QuestRunner : IStageRunner
    {
        public static event Action<List<OnboardingQuestTask>> OnQuestTasksUpdated;

        public bool TrackingMarkerActive { get; private set; }
        public bool IsComplete { get; private set; }

        public Quest Quest { get; private set; }
        public QuestStage Stage { get; private set; }

        private bool _dontTick;
        private List<OnboardingQuestTask> _activeTasks;
        private CompletionConditionListener _completionConditionListener;

        public QuestRunner(QuestStage stage)
        {
            _completionConditionListener = new CompletionConditionListener(stage.completionConditions);

            // Clone to prevent data persistence between runs
            Quest = Object.Instantiate(stage.quest);
            Stage = stage;

            _activeTasks = new();
            foreach (var task in Quest.tasks)
            {
                _activeTasks.Add(task);
                task.Init(stage);
            }
            OnQuestTasksUpdated?.Invoke(Quest.tasks);
            BeginTrackMarker();
        }

        public void Tick()
        {
            if (_dontTick)
            {
                return;
            }

            var questComplete = true;
            for (int i = _activeTasks.Count - 1; i >= 0; i--)
            {
                var task = _activeTasks[i];
                if (task == null)
                {
                    Log.Error($"Active task of quest {Quest.name} at index {i} is null");
                    continue;
                }

                if (task.CompletionEventTriggered)
                {
                    task.Complete = true;
                    task.Cleanup();
                    _activeTasks.RemoveAt(i);
                    OnQuestTasksUpdated?.Invoke(Quest.tasks);
                }
                else if (!task.Optional)
                {
                    questComplete = false;
                }
            }

            if (questComplete && _completionConditionListener.Complete)
            {
                IsComplete = true;
                _dontTick = true;
            }
        }

        public void Cleanup()
        {
            foreach (var task in _activeTasks)
            {
                task.Cleanup();
            }
            _completionConditionListener.Cleanup();
            StopTrackMarker();
        }

        public void OnChainTracked(bool tracked)
        {
            if (tracked)
            {
                BeginTrackMarker();
            }
            else
            {
                StopTrackMarker();
            }
        }

        public void BeginTrackMarker()
        {
            StopTrackMarker();
            if (Quest.tracker != null)
            {
                Quest.tracker.OnTrackingTargetChanged += OnTrackerTargetChanged;
                Quest.tracker.Activate();
                TrackingMarkerActive = true;
            }
        }

        public void StopTrackMarker()
        {
            if (TrackingMarkerActive)
            {
                Quest.tracker.Deactivate();
                Quest.tracker.OnTrackingTargetChanged -= OnTrackerTargetChanged;

                if (Quest.tracker.TrackedTarget != null)
                {
                    QuestTrackedEntities.RemoveEntity(Quest.tracker.TrackedTarget.Value);
                }

                TrackingMarkerActive = false;
            }
        }

        private void OnTrackerTargetChanged(QuestTrackTarget? oldTarget, QuestTrackTarget? newTarget)
        {
            if (oldTarget != null)
            {
                QuestTrackedEntities.RemoveEntity(oldTarget.Value);
            }

            if (newTarget != null)
            {
                QuestTrackedEntities.AddEntity(newTarget.Value);
            }

            // To re-render the description text in the tracking UI.
            OnQuestTasksUpdated?.Invoke(Quest.tasks);
        }
    }
}