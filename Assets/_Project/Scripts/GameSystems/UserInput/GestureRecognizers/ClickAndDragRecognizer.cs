using UnityEngine;

internal class ClickAndDragRecognizer
{
    public delegate void ClickAndDrag(Vector3 mousePosition);

    private const float MINHoldDuration = 0.05f;
    private bool _inProgress;
    public ClickAndDrag OnBegan;
    public ClickAndDrag OnEnded;
    public ClickAndDrag OnUpdated;
    private bool _pending;
    private float _startClickTime;

    public bool Handle()
    {
        if (Input.touchCount == 0 && Input.GetMouseButton(0) && !_pending && !_inProgress)
        {
            _pending = true;
            _startClickTime = Time.time;
            return false;
        }

        if (_pending && !Input.GetMouseButton(0))
        {
            _pending = false;
            return false;
        }

        if (Input.GetMouseButton(0) && Time.time - _startClickTime > MINHoldDuration)
        {
            _pending = false;
            if (!_inProgress)
            {
                OnBegan(Input.mousePosition);
                _inProgress = true;
            }

            OnUpdated(Input.mousePosition);
            return true;
        }

        if (_inProgress)
        {
            _inProgress = false;

            OnEnded(Input.mousePosition);
            return true;
        }

        return false;
    }
}