using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class PlayerHousingModal
    {
        public partial class MoveInOverlay : RishElement<MoveInOverlayProps, MoveInOverlayState>
        {
            protected override Element Render() => SimpleConfirmationOverlay.Create(
                title: State.movedIn ? "Welcome Home" : "Move In",
                text: State.movedIn ? "You’ve moved into your new home. Congratulations!" : "Make this your home? You can relocate your home to another location in the future if you decide! Moving a non-empty house can take a while.",
                confirmButtonText: State.movedIn ? "Enter Home" : "Move In",
                confirmAction: Confirm,
                cancelAction: CloseOverlay);

            private void Confirm()
            {
                if (State.movedIn)
                {
                    Enter();
                }
                else
                {
                    MoveIn();
                }
            }

            private void Enter()
            {
                CloseOverlay();
                MainSceneController.EnterPlayerHousing(Player.LocalEntityId);
            }
            private void MoveIn()
            {
                SpacetimeService.conn.Reducers.PlayerHousingUpdate(Props.entityId);
                SetMovedIn(true);
            }

            private void CloseOverlay() => Props.closeOverlay?.Invoke();
        }

        [RishValueType]
        public struct MoveInOverlayProps
        {
            public ulong entityId;

            [IgnoreComparison]
            public Action closeOverlay;
        }

        [RishValueType]
        public struct MoveInOverlayState
        {
            public bool movedIn;
        }
    }
}