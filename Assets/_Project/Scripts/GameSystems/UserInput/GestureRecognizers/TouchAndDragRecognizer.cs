using System;
using UnityEngine;

internal class TouchAndDragRecognizer
{
    public delegate void TouchAndDrag(Touch touch);

    public TouchAndDrag OnBegan;
    public Action OnEnded;
    public TouchAndDrag OnRecongized;
    public TouchAndDrag OnUpdated;

    public float MINDuration = 0.15f;
    public float StartDuration = 0.15f;

    private float _touchDistance; // Allowable touch distance while recognizing
    private static float _sensitivity = 0.1f;
    private float _duration;
    private bool _recognizeInProgress;
    private bool _inProgress;
    private float _touchTime;

    public static void SetSensitivity(float sensitivity)
    {
        _sensitivity = sensitivity;
    }

    public bool Handle()
    {
        var handled = false;
        var touches = Input.touches;
        if (touches.Length != 1)
        {
            if (_inProgress)
            {
                OnEnded?.Invoke();
                handled = true;
            }

            _duration = 0;
            _recognizeInProgress = false;
            _inProgress = false;
            return handled;
        }

        var touch = touches[0];

        if (touch.phase == TouchPhase.Began)
        {
            _touchTime = Time.time;
            _touchDistance = touch.deltaPosition.magnitude;
            _recognizeInProgress = true;
        }
        else
        {
            _touchDistance += touch.deltaPosition.magnitude;
        }

        _duration = Time.time - _touchTime;
        if (_recognizeInProgress && _touchDistance / ScreenUtils.DPI() < _sensitivity)
        {
            if (_duration > StartDuration)
            {
                OnBegan?.Invoke(touch);
                handled = true;
            }

            if (_duration > MINDuration)
            {
                _recognizeInProgress = false;
                _inProgress = true;
                OnRecongized?.Invoke(touch);
                OnUpdated?.Invoke(touch);
                handled = true;
            }
        }

        if (_inProgress)
        {
            OnUpdated?.Invoke(touch);
            handled = true;
        }

        if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            if (_inProgress)
            {
                OnEnded?.Invoke();
                handled = true;
            }

            _duration = 0;
            _recognizeInProgress = false;
            _inProgress = false;
        }

        return handled;
    }
}