using System;
using System.Linq;
using BitCraft;
using BitCraft.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class MiddleClickPanRecognizer
{
    public event Action OnRecognized;
    public event Action OnSingleClick;

    private bool Panning { get; set; }
    private float LastTimestamp { get; set; }
    private float StartTimeStamp { get; set; }

    public Vector2 Velocity;

    const float CLICK_MAX_DURATION = 0.3f;
    const float CLICK_MAX_DISTANCE_SQR = 10 * 10;

    public bool Handle()
    {

        var click = HotkeysActions.BasicControls.CameraPan.IsPressed();
        if (!click)
        {
            if (Panning)
            {
                // if (Time.time - StartTimeStamp < CLICK_MAX_DURATION && Mouse.current.delta.ReadValue().sqrMagnitude < CLICK_MAX_DISTANCE_SQR)
                // {
                //     if (HotkeysActions.BasicControls.CameraPan.GetBindingDisplayString(3, InputBinding.DisplayStringOptions.DontIncludeInteractions) != HotkeysActions.BasicControls.Interact.GetBindingDisplayString(3, InputBinding.DisplayStringOptions.DontIncludeInteractions))
                //     {
                //         OnSingleClick?.Invoke();
                //     }
                // }
                Panning = false;
            }
            return false;
        }

        if (!Panning && RishInput.HasPointerOver())
        {
            return false;
        }
        if (!Panning)
        {
            StartTimeStamp = LastTimestamp = Time.time;
            Panning = true;

            return false;
        }

        var deltaTime = Time.time - LastTimestamp;
        LastTimestamp = Time.time;

        var delta = Mouse.current.delta.ReadValue();
        var invertedXMultiplier = UserPrefs.InvertedXAxis ? 1f : -1f;
        var invertedYMultiplier = UserPrefs.InvertedYAxis ? 1f : -1f;
        delta *= 2f; //Just some magical value that makes the velocity similar to the old input system
        delta.x *= -1f;
        delta.x *= invertedXMultiplier;
        delta.y *= invertedYMultiplier;

        var pixelsPerSecond = delta / deltaTime;
        Velocity = pixelsPerSecond / ScreenUtils.DPI();
        OnRecognized?.Invoke();
        return true;
    }
}