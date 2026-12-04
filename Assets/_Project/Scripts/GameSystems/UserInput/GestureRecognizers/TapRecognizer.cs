using BitCraft.UI;
using UnityEngine;

public class TapRecognizer
{
    public delegate void Tap(Touch touch);

    private const float MAXTouchDuration = 0.4f;
    private const float MAXTouchInterval = 0.5f;
    private const float MAXTouchDistance = 0.1f;
    private bool _inProgress;
    private int _numTaps;
    public int NumTapsRequired = 1;
    public Tap OnRecongized;
    private float _touchDistance;
    private float _touchTime;

    public void Handle()
    {
        var touches = Input.touches;
        if (touches.Length != 1 || RishInput.HasPointerOver())
        {
            _inProgress = false;
            return;
        }

        var touch = touches[0];

        if (touch.phase == TouchPhase.Began)
        {
            _touchTime = Time.time;
            _touchDistance = touch.deltaPosition.magnitude;
            if (_touchTime == 0 || Time.time - _touchTime > MAXTouchInterval
            ) // If too much time has elapsed, forget previous taps
            {
                _numTaps = 0;
            }

            _inProgress = true;
        }
        else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
        {
            if (_inProgress && Time.time - _touchTime < MAXTouchDuration &&
                _touchDistance / ScreenUtils.DPI() < MAXTouchDistance)
            {
                _numTaps += 1;
                if (_numTaps >= NumTapsRequired)
                {
                    OnRecongized?.Invoke(touch);
                    _numTaps = 0;
                    _inProgress = false;
                }
            }
            else
            {
                // If the touch was down for too long, forget previous taps
                _numTaps = 0;
                _inProgress = false;
            }
        }
        else
        {
            _touchDistance += touch.deltaPosition.magnitude;
        }
    }
}