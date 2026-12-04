using System.Text.Json;

namespace BitCraft.MobMonitor
{
    public class Config
    {
        public enum Logging
        {
            Verbose = 0,
            Info = 1,
            Warn = 2,
            Error = 3,
        }

        // Instance Properties
        public Logging logLevel { get; set; } = Logging.Info; // loaded from config
        public ulong[] trackedMobs { get; set; } = []; // loaded from config
        private string token; // loaded from environment variable

        private ulong[] previousTrackedMobs { get; set; } = [];

        // Public Config Properties
        public static Logging LogLevel => Instance.logLevel;
        public static ulong[] TrackedMobs => Instance.trackedMobs;
        public static string Token => Instance.token;

        private static Config Instance { get; set; }

        public static void Load()
        {
            var configPath = "/app/MobMonitorClient/Config/config.json";

            var configText = "{}";
            if (File.Exists(configPath))
            {
                configText = File.ReadAllText(configPath);
            }
            else
            {
                Console.WriteLine($"No config file found at path: {configPath}");
            }

            Console.WriteLine($"configText: {configText}");
            Instance = JsonSerializer.Deserialize<Config>(configText);
            Instance.token = Environment.GetEnvironmentVariable("SPACETIME_AUTH_TOKEN");
            UpdateTracking();

            Log.Info("Loaded Config");
            Log.Info($"LogLevel: {LogLevel}");
            Log.Info($"Tracked mobs count: {Instance.trackedMobs.Count()}");
        }

        static void UpdateTracking()
        {
            foreach (var entityId in TrackedMobs)
            {
                if (!Instance.previousTrackedMobs.Contains(entityId))
                {
                    MobMonitor.ToggleTracking(entityId);
                }
            }
            Instance.previousTrackedMobs = TrackedMobs;
        }
    }
}
