using UnityEngine;

public struct Device
{
    private static float DeviceDiagonalSizeInInches()
    {
        var screenWidth = Screen.width / Screen.dpi;
        var screenHeight = Screen.height / Screen.dpi;
        var diagonalInches = Mathf.Sqrt(Mathf.Pow(screenWidth, 2) + Mathf.Pow(screenHeight, 2));
        return diagonalInches;
    }

    public static bool IsTablet()
    {
#if UNITY_IOS
        bool deviceIsIpad = UnityEngine.iOS.Device.generation.ToString().Contains("iPad");
        return deviceIsIpad;
#elif UNITY_ANDROID
        float aspectRatio = Mathf.Max(Screen.width, Screen.height) / Mathf.Min(Screen.width, Screen.height);
        return (DeviceDiagonalSizeInInches() > 6.5f && aspectRatio < 2f);
#else
        return false;
#endif
    }
}