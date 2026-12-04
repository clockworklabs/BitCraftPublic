using System;
using System.Linq;
using UnityEngine;

public class RotationRecognizer
{
    public event Action OnRecognized;

    public Vector2 Position;
    public float Rotation;
    private readonly float _rotationThreshold = 12f;
    private float _totalRotation;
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

        newDiff /= ScreenUtils.DPI();
        oldDiff /= ScreenUtils.DPI();

        var theta = Vector2.SignedAngle(newDiff, oldDiff);

        _totalRotation += Mathf.Abs(theta);

        if (!(_totalRotation > _rotationThreshold))
        {
            return;
        }

        Rotation += theta;
        Velocity = 2 * theta / (touch1.deltaTime + touch2.deltaTime);
        Position = (touch1.position + touch2.position) / 2;

        OnRecognized?.Invoke();
    }
}