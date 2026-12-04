using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class WaitForTime : AtomicAction
    {
        [SerializeField]
        private float time;

        public override string Description => "Waits a set number of seconds before moving onto the next action.";

        private float _timeRemaining;

        public override void Execute()
        {
            if (time <= 0)
            {
                Done();
                return;
            }

            _timeRemaining = time;
        }

        public override void Tick()
        {
            _timeRemaining -= Time.deltaTime;
            if (_timeRemaining <= 0)
            {
                Done();
            }
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
        }
    }
}