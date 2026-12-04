public class Time
{
    private static readonly long StartupTime = DateTimeOffset.Now.ToUnixTimeMilliseconds();

    public static float RealtimeSinceStartup { get; private set; }
    private static float RealtimeSinceStartup_Live
    {
        get
        {
            long now = DateTimeOffset.Now.ToUnixTimeMilliseconds();
            return 0.001f * (now - StartupTime);
        }
    }

    public static void UpdateCachedValues()
    {
        RealtimeSinceStartup = RealtimeSinceStartup_Live;
    }
}