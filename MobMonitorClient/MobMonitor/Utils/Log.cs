using BitCraft.MobMonitor;

internal static class Log
{
    private static string LogPrefix => $"[{DateTime.Now:HH:mm:ss.fff}]";

    public static string WorldInfo
    {
        get
        {
            var g = BitCraft.Spacetime.WorldRegionState.Region;
            return $"World {g.WorldWidthChunks}x{g.WorldHeightChunks}";
        }
    }

    public static void Verbose(object msg)
    {
        if (Config.LogLevel == Config.Logging.Verbose)
        {
            Console.WriteLine($"{LogPrefix}[V] {msg}");
        }
    }

    public static void Info(object msg)
    {
        if (Config.LogLevel <= Config.Logging.Info)
        {
            Console.WriteLine($"{LogPrefix} {msg}");
        }
    }

    public static void Warning(object msg)
    {
        if (Config.LogLevel <= Config.Logging.Warn)
        {
            Console.WriteLine($"[WARN] {LogPrefix} {msg}");
        }
    }

    public static void Error(object msg)
    {
        if (Config.LogLevel <= Config.Logging.Error)
        {
            Console.WriteLine($"[ERROR] {LogPrefix} {msg}");
        }
    }

    public static void Exception(Exception e)
    {
        Console.WriteLine($"[EXCEPTION] {e}");
    }
}