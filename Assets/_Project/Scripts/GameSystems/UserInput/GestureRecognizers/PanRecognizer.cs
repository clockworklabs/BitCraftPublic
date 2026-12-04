using System;
using System.Linq;
using UnityEngine;

public class PanRecognizer
{
    public event Action OnRecognized;

    public Vector2 Position { get; private set; }
    public Vector2 Velocity { get; private set; }

    public bool Handle()
    {
        var touches = Input.touches.Where(x => x.deltaTime > 0).ToArray();
        var touchesCount = touches.Length;
        if (touchesCount != 1 || touches[0].deltaTime == 0)
        {
            return false;
        }

        var touch = touches[0];

        if (touch.phase != TouchPhase.Moved)
        {
            return false;
        }

        Position = touch.position;
        var pixelsPerSecond = touch.deltaPosition / touch.deltaTime;
        Velocity = pixelsPerSecond / ScreenUtils.DPI();
        OnRecognized?.Invoke();
        return true;
    }
}