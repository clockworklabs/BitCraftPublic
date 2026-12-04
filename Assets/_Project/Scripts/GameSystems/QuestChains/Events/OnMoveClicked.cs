using Sappy;

namespace BitCraft.Onboarding.New
{
    public partial class OnMoveClicked : OnboardingEvent
    {
        private PlayerActionController PlayerAction => PlayerActionController.Shared;
        private FloatHexTile _startPosition;
        private FloatHexTile _target;

        public override string Description => "Triggers when the player to clicks once to move.";

        public override void Activate()
        {
            base.Activate();
            _startPosition = Player.Local.FloatCoordinates;

            PlayerAction.OnGroundClick += OnMove;
            Player.Local.PlayerMoved.Add(Sappy.OnPlayerMove);
        }

        public override void Deactivate()
        {
            base.Deactivate();
            PlayerAction.OnGroundClick -= OnMove;
            Player.Local.PlayerMoved.Remove(Sappy.OnPlayerMove);
        }

        private void OnMove(FloatHexTile target)
        {
            if (Player.Local.FloatCoordinates == target)
            {
                return;
            }

            _target = target;
        }

        [SapTarget]
        private void OnPlayerMove()
        {
            var coordinates = Player.Local.FloatCoordinates;
            if (coordinates != _target && coordinates.DistanceTo(_startPosition) < 3)
            {
                return;
            }

            TriggerEvent();
        }
    }
}