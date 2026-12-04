namespace BotClient;

internal static class Logger
{
    public static void Info(object message)
    {
        Console.WriteLine(message);
    }

    public static void Verbose(ulong entityId, object message)
    {
        if (AppSettings.Instance.DebugEntityId == entityId)
        {
            Info($"[{entityId}] {message}");
        }
    }

    public static void Error(object message) => Info(message);

    public static void Error(ulong entityId, object message) => Info($"[{entityId}] {message}");
}