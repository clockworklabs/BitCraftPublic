using System;
using BitCraft.StaticData;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    [Serializable]
    public abstract class AtomicAction
    {
        public bool IsComplete { get; private set; }
        public QuestChain Chain { get; set; }
        public ActionsRunner Runner { get; set; }

        [ShowInInspector, PureLabel, PropertyOrder(-1)]
        public abstract string Description { get; }

        public void Skip()
        {
            Done();
            SkipState();
        }

        public abstract void Execute();

        public abstract void Tick();

        public abstract void SkipState();

        public abstract void Cleanup();

        protected void Done()
        {
            IsComplete = true;
        }
    }
}