using UnityEngine;
using UnityEngine.UI;

public static class ScreenUtils
{
    private static float _referenceWidth;

    private static float ReferenceWidth
    {
        get
        {
            if (_referenceWidth <= 0)
            {
                _referenceWidth = Object.FindObjectOfType<CanvasScaler>().referenceResolution.x;
            }

            return _referenceWidth;
        }
    }

    public static float DPI()
    {
        return Screen.dpi != 0 ? Screen.dpi : 96;
    }

    public static Rect TopDangerZone()
    {
        var start = Screen.safeArea.yMin + Screen.safeArea.height;
        var rect = new Rect(0, start, Screen.width, Screen.height - start);
        if (rect.height < 5f)
        {
            rect.height = 5f;
        }

        return rect;
    }

    public static Rect BottomDangerZone()
    {
        if (TouchScreenKeyboard.area.height > 0)
        {
            return new Rect(0, 0, Screen.width, TouchScreenKeyboard.area.height);
        }

        var rect = new Rect(0, 0, Screen.width, Screen.safeArea.yMin - 55f);
        if (rect.height < 5f)
        {
            rect.height = 5f;
        }

        return rect;
    }

    public static float PixelsPerPoint()
    {
        return Screen.width / ReferenceWidth;
    }

    public static Color DangerZoneColor()
    {
        //return new Color(1, 0.6431373f, 0, 1);
        return Color.clear;
    }
}