using System;
using BitCraft;
using BitCraft.UI;
using UnityEngine;

public class LongPressRecognizer
{
    public delegate void LongPress(Touch touch);

    public LongPress OnBegan;
    public Action OnCanceled;
    public LongPress OnRecongized;

    public float MINDuration = 0.5f;
    public float StartDuration = 0.15f;
    public float Duration { get; private set; }

    private static float _sensitivity = 0.1f;
    private bool _inProgress;
    private float _touchDistance;
    private float _touchTime;

    public static void SetSensitivity(float sensitivity)
    {
        _sensitivity = sensitivity;
    }

    public void Handle()
    {
        var touches = Input.touches;
        if (touches.Length != 1 || RishInput.HasPointerOver(!CameraController.Instance.ShowingMap))
        {
            if (_inProgress)
            {
                OnCanceled?.Invoke();
            }

            Duration = 0;
            _inProgress = false;
            return;
        }

        var touch = touches[0];

        if (touch.phase == TouchPhase.Began)
        {
            _touchTime = Time.time;
            _touchDistance = touch.deltaPosition.magnitude;
            _inProgress = true;
        }
        else
        {
            _touchDistance += touch.deltaPosition.magnitude;
        }

        Duration = Time.time - _touchTime;
        if (_inProgress && _touchDistance / ScreenUtils.DPI() < _sensitivity)
        {
            if (Duration > MINDuration)
            {
                _inProgress = false;
                OnRecongized?.Invoke(touch);
            }
            else if (Duration > StartDuration)
            {
                OnBegan?.Invoke(touch);
            }
        }

        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            if (_inProgress)
            {
                OnCanceled?.Invoke();
            }

            Duration = 0;
            _inProgress = false;
        }
    }
}