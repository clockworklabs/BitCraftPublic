using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace BitCraft
{
    /// <summary>
    /// Values that describe a single server (world) the client can connect to.
    /// A config file can either define these at the top level (single server) or provide a
    /// <c>servers</c> list where each entry overrides the top-level values for that server.
    /// </summary>
    [Serializable]
    public class ServerConfig
    {
        [SerializeField]
        private string name;
        public string Name => name;

        [SerializeField]
        private string mapFilesPrefix;
        public string MapFilesPrefix => mapFilesPrefix;

        [SerializeField]
        private string addressableLoadUrl;
        public string AddressableLoadUrl => addressableLoadUrl;

        [SerializeField]
        private string apiServerUrl;
        public string ApiServerUrl => apiServerUrl;

        [SerializeField]
        private string bugReportUrl;
        public string BugReportUrl => bugReportUrl;

        [SerializeField]
        private string titleScreenAnnouncementsUrl;
        public string TitleScreenAnnouncementsUrl => titleScreenAnnouncementsUrl;

#if !BITCRAFT_PRODUCTION
        [SerializeField]
        private bool enableInGameCheats;
        public bool EnableInGameCheats => enableInGameCheats;
#endif

        [SerializeField]
        private bool floatingOriginEnabled;
        public bool FloatingOriginEnabled => floatingOriginEnabled;

        [SerializeField]
        private string worldMapFilesURL;
        public string WorldMapFilesURL => worldMapFilesURL;

        [SerializeField]
        private string subtitle;
        public string Subtitle => subtitle;

        [SerializeField]
        private bool isNew;
        public bool IsNew => isNew;

        [SerializeField]
        private bool isLegacy;
        public bool IsLegacy => isLegacy;

        [SerializeField]
        private string displayName;

        /// <summary>Label shown to players; falls back to the name, then the API server URL.</summary>
        public string DisplayName => !string.IsNullOrWhiteSpace(displayName) ? displayName
            : !string.IsNullOrWhiteSpace(name) ? name
            : apiServerUrl;
    }

    [Serializable]
    public class Config : ServerConfig
    {
        private const string ServersKey = "servers";

        [SerializeField]
        private int winterStage;

        public static bool IsProductionBuild { get; private set; } = false;

#if BITCRAFT_PRODUCTION
        public static string ConfigFile = "production.json";
#else
        public static string ConfigFile = "development.json";
#endif
        /// <summary>Top-level (shared) values from the selected configuration file.</summary>
        private static Config Instance { get; set; }

        /// <summary>
        /// Servers declared in the <c>servers</c> list of the loaded config. Empty when the config
        /// describes a single server at the top level.
        /// </summary>
        private static List<ServerConfig> ServerList { get; } = new();
        public static IReadOnlyList<ServerConfig> Servers => ServerList;

        /// <summary>True when the loaded config contains a list of servers the player can pick from.</summary>
        public static bool HasServerList => ServerList.Count > 0;

        /// <summary>Raised after the active server changes through <see cref="SelectServer(int)"/>.</summary>
        public static event Action OnActiveServerChanged;

        /// <summary>The server whose values back the static accessors below.</summary>
        public static ServerConfig ActiveServer => HasServerList ? ServerList[ActiveServerIndex] : Instance;

        public static int ActiveServerIndex
        {
            get
            {
                if (!HasServerList) return -1;

                var selected = UserPrefs.SelectedServer.Value;
                if (!string.IsNullOrEmpty(selected))
                {
                    for (var i = 0; i < ServerList.Count; i++)
                    {
                        if (ServerList[i].Name == selected) return i;
                    }
                }

                return 0;
            }
        }

        public static string MapFilesPrefix => ActiveServer.MapFilesPrefix;

        // This is used by the addressable system and is accessed by string name.
        // The fact that there are no references to this field doesn't mean it's not used.
        public static string AddressableLoadUrl => ActiveServer.AddressableLoadUrl;

        public static string ApiServerUrl => ActiveServer.ApiServerUrl;

        public static string BugReportUrl => ActiveServer.BugReportUrl;

        public static string TitleScreenAnnouncementsUrl => ActiveServer.TitleScreenAnnouncementsUrl;

#if !BITCRAFT_PRODUCTION
        public static bool EnableInGameCheats => ActiveServer.EnableInGameCheats;
#endif

        public static bool FloatingOriginEnabledEnabled => ActiveServer.FloatingOriginEnabled;

        public static string WorldMapFilesURL => ActiveServer.WorldMapFilesURL;

        /// <summary>
        /// Seasonal winter weather: 1 = early snow, 2 = settling snow, 3 = full winter.
        /// 0, or leaving the key out of the config, turns winter weather off.
        /// Top-level only (not per server); <see cref="GlobalSnowStartup"/> reads it once at startup.
        /// </summary>
        public static int WinterStage => Instance?.winterStage ?? 0;

        public static bool UseLocalWorldMapFiles => string.IsNullOrEmpty(WorldMapFilesURL);

        public static bool Initialized { get; private set; } = false;

        public static void Load()
        {
            Initialized = false;
#if BITCRAFT_PRODUCTION
            IsProductionBuild = true;
#endif
            var basePath = Path.Combine(Application.streamingAssetsPath, "Config");

            var configPath = Path.Combine(basePath, ConfigFile);
            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException($"Required config file is missing: {configPath}", configPath);
            }

            JObject merged;
            try
            {
                merged = JObject.Parse(File.ReadAllText(configPath));
            }
            catch (Newtonsoft.Json.JsonException exception)
            {
                throw new InvalidDataException($"Invalid JSON in config file: {configPath}", exception);
            }

            Debug.Log($"Loaded config from {ConfigFile}");

            var servers = merged[ServersKey] as JArray;
            merged.Remove(ServersKey);

            Instance = JsonUtility.FromJson<Config>(merged.ToString());

            ServerList.Clear();
            if (servers != null)
            {
                foreach (var server in servers)
                {
                    if (server is not JObject serverObject) continue;

                    // Each server starts from the shared top-level values and overrides what it declares.
                    var serverJson = (JObject)merged.DeepClone();
                    serverJson.Merge(serverObject, new JsonMergeSettings
                    {
                        MergeArrayHandling = MergeArrayHandling.Replace,
                        MergeNullValueHandling = MergeNullValueHandling.Ignore
                    });

                    ServerList.Add(JsonUtility.FromJson<ServerConfig>(serverJson.ToString()));
                }
            }

            if (HasServerList)
            {
                Debug.Log($"Config contains {ServerList.Count} servers, active: {ActiveServer.DisplayName}");
            }

            ApplyActiveServer();
            Initialized = true;
        }

        /// <summary>Selects a server from <see cref="Servers"/> by index and persists the choice.</summary>
        public static void SelectServer(int index)
        {
            if (!HasServerList || index < 0 || index >= ServerList.Count) return;
            if (index == ActiveServerIndex) return;

            UserPrefs.SelectedServer.TargetValue = ServerList[index].Name ?? string.Empty;
            UserPrefs.SelectedServer.Apply();
            UserPrefs.SelectedServer.Save();
            PlayerPrefs.Save();

            Debug.Log($"Switched active server to {ActiveServer.DisplayName}");

            ApplyActiveServer();
            OnActiveServerChanged?.Invoke();
        }

        private static void ApplyActiveServer()
        {
#if !BITCRAFT_PRODUCTION
#if UNITY_EDITOR
            CheatModes.IsGameMaster = EnableInGameCheats | UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_GM_OVERRIDE, false);
#else
            CheatModes.IsGameMaster = EnableInGameCheats;
#endif
#endif
        }
    }
}