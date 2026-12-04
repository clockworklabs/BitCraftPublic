using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BasicProgressBar : MonoBehaviour
{
    public Image Bar;

    private int _maxVal;

    private int _curVal;

    public int MaxValue
    {
        get => _maxVal;
        set => _maxVal = value;
    }

    public int Value
    {
        get => _curVal;
        set
        {
            _curVal = value;
            if (_curVal > _maxVal)
                _curVal = _maxVal;
            float newVal = (float)_curVal / _maxVal;
            if (newVal >= 0f || newVal <= 1f)
                Bar.fillAmount = newVal;
        }
    }

}