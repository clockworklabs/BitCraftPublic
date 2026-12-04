using BitCraft;
using BitCraft.UI;
using UnityEngine;
using UnityEngine.InputSystem;

public class TargetRecognizer
{
    public delegate void Click(Vector3 mousePosition);

    public Click OnRecognize;

    public void Handle()
    {
        if (Mouse.current == null)
        {
            return;
        }

        if (HotkeysActions.BasicControls.Target.WasPressedThisFrame())
        {
            OnRecognize?.Invoke(Mouse.current.position.ReadValue());
        }
    }
}