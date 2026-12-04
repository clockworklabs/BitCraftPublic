using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class ClearTravelerDialogue : AtomicAction
    {
        public override string Description => "Clears the dialogue from the traveler with whom the player is interacting.";

        public override void Execute()
        {
            DialogueContext.Cancel(TravelerEntity.PlayerTalkingToTravelerEntityId);
            Done();
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
        }
    }
}