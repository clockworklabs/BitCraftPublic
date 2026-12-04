using BitCraft.Spacetime;
using BitCraft.UI.Randy;
using PlayerUsernameState = BitCraft.Global.PlayerUsernameState;

namespace BitCraft.Onboarding.New
{
    public class PromptForUsername : AtomicAction
    {
        public override string Description => "Displays an input field for the player to enter their username. When the player is done, the username is sent to the server, and this action waits until the username has been successfully set on the server.";
        public override void Execute()
        {
            // Check if username is already set. If so, skip the prompt.
            var username = SpacetimeService.conn.Db.PlayerUsernameState.EntityId.Find(Player.LocalEntityId);
            if (username != null && username.Username != $"player{Player.LocalEntityId}")
            {
                UIState.Close(ModalType.SetPlayerNickname);
                Done();
                return;
            }

            UIState.Open(ModalType.SetPlayerNickname);
            UIState.AddStickyModal(ModalType.SetPlayerNickname);

            SpacetimeService.global.Db.PlayerUsernameState.OnUpdate += OnUsernameUpdate;
        }

        public override void Tick()
        {
        }

        public override void SkipState()
        {
        }

        public override void Cleanup()
        {
            SpacetimeService.global.Db.PlayerUsernameState.OnUpdate -= OnUsernameUpdate;
        }

        private void OnUsernameUpdate(Global.EventContext context, PlayerUsernameState oldrow, PlayerUsernameState newrow)
        {
            if (newrow.EntityId != Player.LocalEntityId)
            {
                return;
            }
            UIState.Close(ModalType.SetPlayerNickname);
            Done();
        }

    }
}