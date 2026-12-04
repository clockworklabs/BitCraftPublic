using BitCraft;
using BitCraft.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using static BitCraft.UI.Randy.SettingsContent;

public class MoveRecognizer
{
    public delegate void Click(Vector3 mousePosition);

    public Click OnRecognize;

    public Click OnHold;

    public Click OnRelease;

    public bool Holding { get; private set; }

    private bool InitiatedOnUI { get; set; }

    public MoveRecognizer()
    {
        CameraController.Instance.OnShowMapChanged += Instance_OnShowMapChanged;
    }

    private void Instance_OnShowMapChanged(bool showing, bool transitioning)
    {
        UpdateKeybindState(showing);
    }

    public static void UpdateKeybindState(bool isMap)
    {
        if (isMap)
        {
            foreach (var action in KeybindingsScreen.InWorldMoveActions)
            {
                action.Disable();
            }
            HotkeysActions.BasicControls.MoveOnMap.Enable();
        }
        else
        {
            foreach (var action in KeybindingsScreen.InWorldMoveActions)
            {
                action.Enable();
            }
            HotkeysActions.BasicControls.MoveOnMap.Disable();
        }
    }

    public bool Handle(bool ignoreHold)
    {
        if (Mouse.current == null)
        {
            return false;
        }

        // Map movement has its own input action and must not inherit the
        // UI-origin state of a local-world movement gesture.
        if (CameraController.Instance.ShowingMap)
        {
            if (!RishInput.HasPointerOver() && HotkeysActions.BasicControls.MoveOnMap.WasPressedThisFrame())
            {
                OnRecognize(Mouse.current.position.ReadValue());
                return true;
            }
            return false;
        }

        if (HotkeysActions.BasicControls.MoveToCursor.WasPressedThisFrame())
        {
            InitiatedOnUI = RishInput.HasPointerOver();
        }

        if (RishInput.HasPointerOver() || InitiatedOnUI)
        {
            return false;
        }

        if (HotkeysActions.BasicControls.MoveToCursor.WasPressedThisFrame() && !CameraController.Instance.ShowingMap)
        {
            OnRecognize(Mouse.current.position.ReadValue());
            return true;
        }

        if (!ignoreHold && HotkeysActions.BasicControls.MoveToCursor.IsPressed())
        {
            Holding = true;
            OnHold(Mouse.current.position.ReadValue());
            return true;
        }

        if (HotkeysActions.BasicControls.MoveToCursor.WasReleasedThisFrame())
        {
            Holding = false;
            OnRelease(Mouse.current.position.ReadValue());
            return true;
        }

        return false;
    }
}