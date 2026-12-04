using BitCraft.UI.Randy;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class OpenCompendium : AtomicAction
    {
        [SerializeField]
        private CompendiumModal.Tab tab;

        [SerializeField]
        private int entityId;

        public override string Description => "Opens the compendium to a particular spot.";

        public override void Execute()
        {
            UIState.Open(ModalType.Compendium, new CompendiumModalProps()
            {
                initialTab = tab,
                initialSelectedEntityId = Mathf.Max(0, entityId)
            });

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
