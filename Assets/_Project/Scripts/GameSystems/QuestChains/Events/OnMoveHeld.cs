using BitCraft.UI.Randy;
using Sappy;
using UnityEngine;

namespace BitCraft.Onboarding.New
{
    public partial class OnMoveHeld : OnboardingEvent
    {
        private PlayerActionController PlayerAction => PlayerActionController.Shared;
        private int _holdCount;

        public override string Description => "Triggers when the player holds to move.";
        public override void Activate()
        {
            base.Activate();
            Player.Local.PlayerMoved.Add(Sappy.OnPlayerMove);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMove);
        }

        [SapTarget]
        private void OnPlayerMove()
        {
            if (SettingsContent.KeybindingsScreen.MostRecentlySetScheme ==
                SettingsContent.ControlSchemeOverlay.ControlScheme.WASD)
            {
                _holdCount++;
            }
            else
            {
                // Move at least 3 hexes holding the LMB
                if (Input.GetMouseButton(0))
                {
                    _holdCount++;
                }
                else
                {
                    _holdCount = 0;
                }
            }

            if (_holdCount >= 3)
            {
                TriggerEvent();
            }
        }
    }
}