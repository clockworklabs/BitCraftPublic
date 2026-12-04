namespace WorldMapClient.Source.Lib.Utils;

public class Time
{
    public static float time; // stub

    private static long _startupTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();

    public static float realtimeSinceStartup
    {
        get
        {
            long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            return 0.001f * (now - _startupTime);
        }
    }

}