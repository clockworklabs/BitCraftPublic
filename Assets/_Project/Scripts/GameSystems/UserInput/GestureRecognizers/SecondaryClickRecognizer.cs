using BitCraft;
using BitCraft.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class SecondaryClickRecognizer
{
    public delegate void SecondaryClick(Vector3 mousePosition);

    public SecondaryClick OnRecognized;

    public SecondaryClick OnLongClickRecognized;

    private float LastTime { get; set; }
    private bool Holding { get; set; }
    private Vector3 StartPos { get; set; }


    public void Handle()
    {
        if (Mouse.current == null)
        {
            return;
        }

        if (RishInput.HasPointerOver(!CameraController.Instance.ShowingMap))
        {
            Holding = false;
            return;
        }

        if (HotkeysActions.BasicControls.TargetContextMenu.WasPressedThisFrame())
        {
            LastTime = Time.time;
            StartPos = Input.mousePosition;
            OnRecognized?.Invoke(Mouse.current.position.ReadValue());
        }
        else if (HotkeysActions.BasicControls.TargetContextMenu.IsPressed())
        {
            Holding = true;

            if (Time.time - LastTime >= UserPrefs.ContextMenuDelay)
            {
                OnLongClickRecognized(Mouse.current.position.ReadValue());
            }
        }
        else if (HotkeysActions.BasicControls.TargetContextMenu.WasReleasedThisFrame())
        {
            Holding = false;
        }
    }
}