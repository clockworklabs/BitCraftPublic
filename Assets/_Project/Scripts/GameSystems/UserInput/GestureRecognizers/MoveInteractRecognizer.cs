using BitCraft;
using BitCraft.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class MoveInteractRecognizer
{
    public delegate void Click(Vector3 mousePosition);

    public Click OnRecognize;

    public Click OnHold;

    public Click OnRelease;

    public bool Holding { get; private set; }

    private bool InitiatedOnUI { get; set; }
    private bool _hasBeenPressed;

    public bool Handle(bool ignoreHold)
    {
        if (Mouse.current == null)
        {
            return false;
        }

        if (HotkeysActions.BasicControls.TargetMoveInteract.WasPressedThisFrame())
        {
            InitiatedOnUI = RishInput.HasPointerOver();
        }

        if (CameraController.Instance.ShowingMap || RishInput.HasPointerOver() || InitiatedOnUI)
        {
            return false;
        }

        if (HotkeysActions.BasicControls.TargetMoveInteract.WasPressedThisFrame())
        {
            _hasBeenPressed = true;
            OnRecognize(Mouse.current.position.ReadValue());
            return true;
        }

        if (!ignoreHold && HotkeysActions.BasicControls.TargetMoveInteract.IsPressed())
        {
            Holding = true;
            OnHold(Mouse.current.position.ReadValue());
            return true;
        }

        if (_hasBeenPressed && HotkeysActions.BasicControls.TargetMoveInteract.WasReleasedThisFrame())
        {
            _hasBeenPressed = false;
            Holding = false;
            OnRelease(Mouse.current.position.ReadValue());
            return true;
        }

        return false;
    }
}