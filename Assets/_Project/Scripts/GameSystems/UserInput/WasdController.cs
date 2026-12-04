using UnityEngine;
using UnityEngine.InputSystem;
using BitCraft.Combat;

namespace BitCraft
{
    public class WasdController : MonoBehaviour
    {
        private const float LerpSpeed = 15f;

        public static bool IsMoving { get; private set; }
        public static bool IsControlScheme => !string.IsNullOrEmpty(UserPrefs.LoadInputActionOverrides(HotkeysActions.BasicControls.Move));
        private static bool CanMove => !LocalPlayerAction.BlockMovement && Player.Local != null && Player.Local.State != null && !Player.Local.State.Incapacitated && !Player.Local.IsPassenger;

        private Vector2 _inputDirection;
        private Vector2 _finalInputDirection;
        private bool _isAutoRunning;

        private void OnEnable()
        {
            HotkeysActions.BasicControls.Move.started += Move_OnStarted;
            HotkeysActions.BasicControls.Move.performed += Move_OnPerformed;
            HotkeysActions.BasicControls.Move.canceled += Move_OnCanceled;
            // Disabling AutoRun for now
            // HotkeysActions.BasicControls.Autorun.performed += Autorun_OnPerformed;
        }

        private void OnDisable()
        {
            HotkeysActions.BasicControls.Move.started -= Move_OnStarted;
            HotkeysActions.BasicControls.Move.performed -= Move_OnPerformed;
            HotkeysActions.BasicControls.Move.canceled -= Move_OnCanceled;
            // Disabling AutoRun for now
            //HotkeysActions.BasicControls.Autorun.performed -= Autorun_OnPerformed;
            IsMoving = false;
            _inputDirection = Vector2.zero;
            _finalInputDirection = Vector2.zero;
            _isAutoRunning = false;
        }

        private void Update()
        {
            if (_inputDirection == Vector2.zero || !CanMove)
            {
                return;
            }

            _finalInputDirection = Vector2.Lerp(_finalInputDirection, _inputDirection, Time.deltaTime * LerpSpeed);

            if (CombatManager.IsMovementBlockedDuringLeadIn)
            {
                return;
            }

            PlayerActionController.Shared.HoldToMoveController.Move(MainSceneController.Shared.CameraController, _finalInputDirection, false);
        }

        private static void StartMoving()
        {
            if (!CanMove)
            {
                return;
            }

            IsMoving = true;
            CombatManager.AutomaticApproach = false;
            Player.Local._mobileEntityBehavior.ClearMoveCompleteCallback();
            LocalPlayerAction.ClearPath();
            if (CombatManager.IsMovementBlockedDuringLeadIn)
            {
                return;
            }

            Player.Local.StopMove(false);

            var deployable = Player.Local.Deployable;
            if (deployable != null)
            {
                deployable.StopMove(false);
            }
        }

        private void StopMoving()
        {
            if (CanMove && !CombatManager.IsMovementBlockedDuringLeadIn)
            {
                PlayerActionController.Shared.HoldToMoveController.Move(MainSceneController.Shared.CameraController, _inputDirection, true);
            }

            IsMoving = false;
            _inputDirection = Vector2.zero;
            _finalInputDirection = Vector2.zero;
        }

        private void Move_OnStarted(InputAction.CallbackContext context)
        {
            _isAutoRunning = false;
            StartMoving();
        }

        private void Move_OnPerformed(InputAction.CallbackContext context)
        {
            _inputDirection = context.ReadValue<Vector2>();
        }

        private void Move_OnCanceled(InputAction.CallbackContext context)
        {
            if (!_isAutoRunning)
            {
                StopMoving();
            }
        }

        private void Autorun_OnPerformed(InputAction.CallbackContext context)
        {
            if (_isAutoRunning)
            {
                StopMoving();
                _isAutoRunning = false;
                return;
            }

            StartMoving();
            _inputDirection = Vector2.up;
            _isAutoRunning = true;
        }
    }
}