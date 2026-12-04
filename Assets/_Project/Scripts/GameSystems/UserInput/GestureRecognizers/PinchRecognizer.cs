using System;
using System.Linq;
using UnityEngine;

public class PinchRecognizer
{
    public event Action OnRecognized;

    public Vector2 Position;
    public Vector2 PanVelocity;
    public float Velocity;

    public void Handle()
    {
        var touches = Input.touches.Where(x => x.deltaTime > 0).ToArray();
        if (touches.Length != 2)
        {
            return;
        }

        var touch1 = touches[0];
        var touch2 = touches[1];

        if (touch1.phase != TouchPhase.Moved || touch2.phase != TouchPhase.Moved)
        {
            return;
        }

        var newDiff = touch1.position - touch2.position;
        var oldDiff = touch1.position - touch1.deltaPosition - (touch2.position - touch2.deltaPosition);
        var distanceDelta = (newDiff.magnitude - oldDiff.magnitude) / ScreenUtils.DPI();
        Velocity = 2 * distanceDelta / (touch1.deltaTime + touch2.deltaTime);
        Position = (touch1.position + touch2.position) / 2;

        var lastPosition = (touch1.position - touch1.deltaPosition + touch2.position - touch2.deltaPosition) * 0.5f;
        var positionDelta = Position - lastPosition;
        PanVelocity = 2 * positionDelta / (touch1.deltaTime + touch2.deltaTime);

        OnRecognized?.Invoke();
    }
}