namespace WorldMapClient.Source.Lib.Utils;

public static class Logger
{
    public static void Info(object message)
    {
        Console.WriteLine(message);
    }

    public static void Error(object message) => Info(message);

    public static void Error(ulong entityId, object message) => Info($"[{entityId}] {message}");
}