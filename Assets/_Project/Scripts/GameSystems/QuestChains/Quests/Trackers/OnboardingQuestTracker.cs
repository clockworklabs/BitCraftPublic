using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public abstract class OnboardingQuestTracker
    {
        [SerializeField, PropertyOrder(1)]
        private Vector2Int trackerOffset;
        
        public delegate void TrackingChangedHandler(QuestTrackTarget? oldTarget, QuestTrackTarget? newTarget);
        public event TrackingChangedHandler OnTrackingTargetChanged;

        public QuestTrackTarget? TrackedTarget { get; private set; }
        public bool HasTarget => TrackedTarget != null;

        public abstract void Activate();
        public abstract void Deactivate();


        protected void SetTarget(QuestTrackTarget? newTarget)
        {
            if (newTarget != null)
            {
                var t = newTarget.Value;
                t.LocationOffset = new SmallHexTile(trackerOffset.x, trackerOffset.y, t.CenterLocation.Dimension);
                newTarget = t;
            }
            
            if (newTarget == null && TrackedTarget == null)
            {
                return;
            }

            var isDifferent = (newTarget == null && TrackedTarget != null)
                              || (newTarget != null && TrackedTarget == null)
                              || newTarget.Value.EntityId != TrackedTarget.Value.EntityId;
            if (!isDifferent)
            {
                return;
            }

            var oldTarget = TrackedTarget;
            TrackedTarget = newTarget;
            OnTrackingTargetChanged?.Invoke(oldTarget, newTarget);
        }

        protected void SetTarget(ulong entityId, SmallHexTile location, string entityName)
        {
            SetTarget(new QuestTrackTarget
            {
                EntityId = entityId,
                CenterLocation = location,
                EntityName = entityName
            });
        }
    }
}