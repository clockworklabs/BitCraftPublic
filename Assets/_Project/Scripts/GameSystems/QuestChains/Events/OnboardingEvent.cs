using System;
using BitCraft.StaticData;
using Sirenix.OdinInspector;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public abstract class OnboardingEvent
    {
        public event Action OnTriggered;

        [ShowInInspector, PureLabel, PropertyOrder(-1)]
        public abstract string Description { get; }
        public bool HasTriggered { get; private set; }
        public QuestStage QuestStage { get; set; }
        public QuestChain QuestChain => QuestStage?.chain;

        protected void TriggerEvent()
        {
            HasTriggered = true;
            OnTriggered?.Invoke();
        }

        public virtual void Activate()
        {
            HasTriggered = false;
        }

        public virtual void Deactivate()
        {
            HasTriggered = false;
        }
    }
}