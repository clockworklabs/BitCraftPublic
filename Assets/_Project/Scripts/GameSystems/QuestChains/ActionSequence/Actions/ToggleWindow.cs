using BitCraft.UI.Randy;
using Sirenix.OdinInspector;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public class ToggleWindow : AtomicAction
    {
        [SerializeField, ToggleButtons("Open", "Close", true), HorizontalGroup]
        private bool open;

        [SerializeField]
        private bool closeAllModals;

        [SerializeField, HorizontalGroup, HideIf(nameof(closeAllModals))]
        private ModalType window;

        public override string Description => "Opens or closes a particular modal window.";

        public override void Execute()
        {
            if (closeAllModals)
            {
                UIState.CloseAllModals();
            }
            else
            {
                if (open)
                {
                    UIState.Open(window);
                }
                else
                {
                    UIState.Close(window);
                }
            }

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