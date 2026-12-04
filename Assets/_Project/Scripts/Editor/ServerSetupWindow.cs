using System;
using UnityEngine;
using UnityEditor;
using BitCraft.WorldGeneration_4_0;
using BitCraft.WorldGeneration_4_0.Buildings;
using System.IO;
using System.Threading.Tasks;
using System.Text;
using BitCraft.Spacetime;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BitCraft;
using Debug = UnityEngine.Debug;
using EmpireOwnerType = BitCraft.Global.EmpireOwnerType;

public class ServerSetupWindow : EditorWindow
{
    #region UI

    private const string UiPrefsPrefix = "ServerSetupUI.";
    private const string EnvironmentPrefsKey = UiPrefsPrefix + "Environment";
    private const string LocalPrefsPrefix = UiPrefsPrefix + "Local.";
    private const string StagingHost = "";
    private const string EarlyAccessHost = "https://bitcraft-early-access.spacetimedb.com";
    private const string ReleaseHost = "https://bitcraft-release.spacetimedb.com";
    private const string EarlyAccessModulePrefix = "bitcraft-live";
    private const string ReleaseModulePrefix = "idc";
    private const string RemoteWorldDefinitionPath = "Assets/_Project/Tools/WorldGeneration4.0/Definitions/Regions/Dev5x5.asset";
    private enum ServerEnvironment { Local, Staging, EarlyAccess, Release }
    private static readonly string[] EnvironmentNames = { "Local", "Staging", "Early Access", "Release" };
    private static readonly string[] TabNames = { "Develop", "Setup", "Services", "NPC" };
    private GUIStyle WindowStyle;
    private int SelectedTab;
    [SerializeField] private Vector2[] TabScrollPositions = new Vector2[4];
    private bool PublishClear;
    [SerializeField] private bool MagicButtonMobs;
    [SerializeField] private bool MagicButtonPlaceStarterTowns = true;
    [SerializeField] private bool MagicButtonPlaceWatchtowers;
    [SerializeField] private bool InitializePlaceStarterTowns = true;
    [SerializeField] private bool InitializePlaceWatchtowers;
    private bool IsRelayDelayingMessages;
    private int RelayMessageDelayMs;
    [SerializeField] private int InitializeRegionIndex = 1;

    // NPC Watchtower placement settings (persisted via EditorPrefs)
    private int NpcWatchtowerEnergy;
    private int NpcWatchtowerUpkeep;
    private CoverageSettingsAsset CoverageSettingsAssetRef;
    private BuildingDefinition WatchtowerBuildingDefinition;

    [MenuItem("BitCraft/Server Setup", priority = 1)]
    public static void OpenWorldSetupWindow()
    {
        var alreadyOpen = HasOpenInstances<ServerSetupWindow>();
        var window = GetWindow<ServerSetupWindow>("Server Setup");
        if (!alreadyOpen && !window.docked)
            window.position = new Rect(window.position.position, new Vector2(520, 440));
    }

    private void OnEnable()
    {
        InitializeLocalEnvironment();
        ApplyEnvironment();
        minSize = new Vector2(440, 360);
        SelectedTab = Mathf.Clamp(EditorPrefs.GetInt(UiPrefsPrefix + "SelectedTab", 0), 0, TabNames.Length - 1);
        if (TabScrollPositions == null || TabScrollPositions.Length != TabNames.Length)
            TabScrollPositions = new Vector2[TabNames.Length];

        IsRelayDelayingMessages = EditorPrefs.GetBool("ServerSetupDelayRelayMessages", false);
        RelayMessageDelayMs = EditorPrefs.GetInt("ServerSetupRelayMessageDelay", 1000);

        NpcEmpireEditorFields.Load();
        NpcWatchtowerEnergy = EditorPrefs.GetInt("ServerSetupNpcWatchtowerEnergy", 10000);
        NpcWatchtowerUpkeep = EditorPrefs.GetInt("ServerSetupNpcWatchtowerUpkeep", 2);
        CoverageSettingsAssetRef = AssetDatabase.LoadAssetAtPath<CoverageSettingsAsset>(
            EditorPrefs.GetString("ServerSetupCoverageSettingsAsset", "Assets/_Project/Scenes/WorldController/Tools/Paint/T_CoverageSettings.asset"));
        WatchtowerBuildingDefinition = AssetDatabase.LoadAssetAtPath<BuildingDefinition>(
            EditorPrefs.GetString("ServerSetupWatchtowerBuilding", "Assets/_Project/Tools/WorldGeneration4.0/Definitions/Buildings/Watchtower.asset"));
    }

    private void OnGUI()
    {
        if (WindowStyle == null)
            WindowStyle = new GUIStyle { padding = new RectOffset(10, 10, 8, 8) };

        var oldLabelWidth = EditorGUIUtility.labelWidth;
        try
        {
            EditorGUIUtility.labelWidth = 120;
            using (new EditorGUILayout.VerticalScope(WindowStyle))
            {
                var worldDefinition = DrawEnvironmentHeader(out var modulePrefix);
                GUILayout.Space(6);
                var tab = GUILayout.Toolbar(SelectedTab, TabNames);
                if (tab != SelectedTab)
                {
                    SelectedTab = tab;
                    EditorPrefs.SetInt(UiPrefsPrefix + "SelectedTab", tab);
                    // Finish this layout before drawing a different set of controls.
                    GUIUtility.ExitGUI();
                }

                GUILayout.Space(6);
                using (var scroll = new EditorGUILayout.ScrollViewScope(TabScrollPositions[SelectedTab]))
                {
                    TabScrollPositions[SelectedTab] = scroll.scrollPosition;
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        switch (SelectedTab)
                        {
                            case 0: DrawDevelopTab(modulePrefix, worldDefinition); break;
                            case 1: DrawSetupTab(modulePrefix, worldDefinition); break;
                            case 2: DrawServicesTab(modulePrefix, worldDefinition); break;
                            case 3: DrawNpcTab(modulePrefix, worldDefinition); break;
                        }
                    }
                }
            }
        }
        finally
        {
            EditorGUIUtility.labelWidth = oldLabelWidth;
            EditorUtility.ClearProgressBar();
        }
    }

    private WorldRegionDefinition DrawEnvironmentHeader(out string modulePrefix)
    {
        var environment = GetEnvironment();
        var selected = (ServerEnvironment)EditorGUILayout.Popup("Environment", (int)environment, EnvironmentNames);
        if (selected != environment)
        {
            SetEnvironment(selected);
            GUIUtility.ExitGUI();
        }

        // Restore the selected environment if another editor tool changed the shared preferences.
        ApplyEnvironment();
        var tokenKey = UiPrefsPrefix + environment + ".AuthToken";
        var oldToken = PlayerPrefs.GetString(tokenKey, string.Empty);
        var token = EditorGUILayout.TextField("Auth Token", oldToken);
        if (token != oldToken)
        {
            PlayerPrefs.SetString(tokenKey, token);
            PlayerPrefs.Save();
        }

        var oldHost = GetHost();
        var oldPrefix = GetModulePrefix();
        var oldPath = GetWorldDefinitionPath();
        string host;
        EditorGUI.BeginChangeCheck();
        using (new EditorGUI.DisabledScope(environment != ServerEnvironment.Local))
        {
            host = EditorGUILayout.TextField("Host", oldHost);
            modulePrefix = EditorGUILayout.TextField("Module Prefix", oldPrefix).Trim();
        }
        var connectionSettingsChanged = EditorGUI.EndChangeCheck();

        WorldRegionDefinition worldDefinition;
        using (new EditorGUI.DisabledScope(environment != ServerEnvironment.Local))
        {
            EditorGUI.BeginChangeCheck();
            var previousWorld = AssetDatabase.LoadAssetAtPath<WorldRegionDefinition>(oldPath);
            worldDefinition = (WorldRegionDefinition)EditorGUILayout.ObjectField("World Definition",
                previousWorld, typeof(WorldRegionDefinition), false);
            if ((EditorGUI.EndChangeCheck() || connectionSettingsChanged) && environment == ServerEnvironment.Local)
            {
                if (host != oldHost && !host.StartsWith("http"))
                    host = "http://" + host;
                var path = worldDefinition != previousWorld
                    ? (worldDefinition ? AssetDatabase.GetAssetPath(worldDefinition) : string.Empty)
                    : oldPath;
                SaveLocalEnvironment(host.Trim(), modulePrefix, path);
            }
        }

        return worldDefinition;
    }

    private void DrawDevelopTab(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        DrawSection("SERVICES", false);
        DrawHint("Relay, API server, and both map clients");
        MagicButtonMobs = EditorGUILayout.ToggleLeft("Mob monitors", MagicButtonMobs);
        var serviceError = MagicButtonMobs ? GetPopulatedWorldError(worldDefinition) : null;
        using (new EditorGUI.DisabledScope(serviceError != null))
        {
            if (GUILayout.Button("Start services"))
                StartServices(modulePrefix, worldDefinition);
        }
        DrawValidation(serviceError);

        DrawSection("PUBLISH MODULES");
        var regionsError = GetRegionListError(worldDefinition);
        var publishWarning = PublishClear ? "\n\nExisting data in these modules will be cleared. This cannot be undone." : string.Empty;
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(regionsError != null))
            {
                if (GUILayout.Button("All modules") && HasConfirmedAction("Publish all modules",
                    $"Publish module to global and all {worldDefinition.RegionMaps.Length} regions.{publishWarning}"))
                {
                    PublishGlobalModule(modulePrefix + "-global", PublishClear);
                    PublishRegionModules(modulePrefix, worldDefinition.RegionMaps.Length, PublishClear);
                }
            }
            if (GUILayout.Button("Global") && HasConfirmedAction("Publish global module",
                $"Publish module to global.{publishWarning}"))
                PublishGlobalModule(modulePrefix + "-global", PublishClear);
            using (new EditorGUI.DisabledScope(regionsError != null))
            {
                if (GUILayout.Button("Regions") && HasConfirmedAction("Publish region modules",
                    $"Publish module to all {worldDefinition.RegionMaps.Length} regions.{publishWarning}"))
                    PublishRegionModules(modulePrefix, worldDefinition.RegionMaps.Length, PublishClear);
            }
        }
        if (DrawFoldout("PublishOptions", "Publish options"))
            PublishClear = EditorGUILayout.ToggleLeft("Clear existing data", PublishClear);
        // Keep the warning visible even when the options are collapsed.
        if (PublishClear)
            EditorGUILayout.HelpBox("Publishing will clear existing data in the selected modules.", MessageType.Warning);
        DrawValidation(regionsError);

        DrawSection("STATIC DATA");
        using (new EditorGUI.DisabledScope(regionsError != null))
        {
            if (GUILayout.Button("Update all modules") && HasConfirmedAction("Update static data",
                $"Upload static data to {modulePrefix}-global and all {worldDefinition.RegionMaps.Length} region modules."))
                UpdateAllStaticData(modulePrefix, worldDefinition);
        }
        if (DrawFoldout("StaticDataRegion", "Update a specific region"))
        {
            var regionError = DrawRegionSelection(worldDefinition, false);
            using (new EditorGUI.DisabledScope(regionError != null))
            {
                if (GUILayout.Button($"Update region {InitializeRegionIndex}") && HasConfirmedAction("Update region static data",
                    $"Upload static data to region {InitializeRegionIndex}"))
                {
                    var conn = GetDbConnection(GetHost(), $"{modulePrefix}-{InitializeRegionIndex}");
                    StaticDataUpdater.UpdateWithScriptableObjects(conn);
                }
            }
        }

        DrawSection("GENERATE C# BINDINGS");
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("All"))
            {
                GenerateRegionBindings();
                GenerateGlobalBindings();
            }
            if (GUILayout.Button("Global")) GenerateGlobalBindings();
            if (GUILayout.Button("Regions")) GenerateRegionBindings();
        }
    }

    private void DrawSetupTab(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        DrawSection("FULL ENVIRONMENT SETUP", false);
        DrawHint("Clears and republishes modules, uploads world data, and starts services. Usually 5–10 minutes.");
        EditorGUILayout.HelpBox("Existing module data will be cleared.", MessageType.Warning);
        MagicButtonPlaceStarterTowns = EditorGUILayout.ToggleLeft("Place starter towns", MagicButtonPlaceStarterTowns);
        MagicButtonPlaceWatchtowers = EditorGUILayout.ToggleLeft("Place NPC watchtowers", MagicButtonPlaceWatchtowers);
        MagicButtonMobs = EditorGUILayout.ToggleLeft("Include mob monitors", MagicButtonMobs);
        var setupError = GetWorldDataError(worldDefinition);
        if (setupError == null && MagicButtonPlaceWatchtowers)
            setupError = GetWatchtowerSettingsError();
        using (new EditorGUI.DisabledScope(setupError != null))
        {
            if (DrawTintedButton("Reset & set up environment…", new Color(1f, 0.8f, 0.45f)) &&
                HasConfirmedAction("Reset & set up environment",
                    $"Clear and republish global and all {worldDefinition.RegionMaps.Length} region modules, upload world data, and start services.\n\nExisting module data will be lost. This cannot be undone.", true))
                RunInitialSetup(modulePrefix, worldDefinition);
        }
        DrawValidation(setupError);

        DrawDivider();
        if (DrawFoldout("ManualInitialization", "Manual initialization"))
            DrawManualInitialization(modulePrefix, worldDefinition);
    }

    private void DrawManualInitialization(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        InitializePlaceStarterTowns = EditorGUILayout.ToggleLeft("Place starter towns", InitializePlaceStarterTowns);
        InitializePlaceWatchtowers = EditorGUILayout.ToggleLeft("Place NPC watchtowers (all regions only)", InitializePlaceWatchtowers);
        var worldError = GetWorldDataError(worldDefinition);
        var regionsError = worldError ?? (InitializePlaceWatchtowers ? GetWatchtowerSettingsError() : null);
        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(worldError != null))
            {
                if (GUILayout.Button("Initialize global") && HasConfirmedAction("Initialize global module",
                    $"Upload configuration and static data, and initialize global"))
                {
                    var regionSize = worldDefinition.RegionMaps.First(r => r != null).Size;
                    InitializeModule(GetHost(), modulePrefix + "-global", 0, (byte)worldDefinition.RegionMaps.Length);
                    InitializeGlobalModuleData(modulePrefix, (byte)worldDefinition.RegionMaps.Length, regionSize);
                }
            }
            using (new EditorGUI.DisabledScope(regionsError != null))
            {
                if (GUILayout.Button("Initialize regions") && HasConfirmedAction("Initialize region modules",
                    $"Upload configuration, static data, and world terrain to all {worldDefinition.RegionMaps.Length} region modules.\nPlace starter towns: {InitializePlaceStarterTowns}.\nPlace NPC watchtowers: {InitializePlaceWatchtowers}."))
                {
                    byte regions = (byte)worldDefinition.RegionMaps.Length;
                    var regionSize = worldDefinition.RegionMaps.First(r => r != null).Size;
                    for (int i = 0; i < regions; i++)
                    {
                        InitializeRegionInfo(GetHost(), $"{modulePrefix}-{i + 1}", (byte)(i + 1), regions, regionSize);
                        InitializeModule(GetHost(), $"{modulePrefix}-{i + 1}", (byte)(i + 1), regions, worldDefinition.RegionMaps[i], InitializePlaceStarterTowns);
                    }
                    if (InitializePlaceWatchtowers)
                        PlaceWatchtowers(GetHost(), modulePrefix, worldDefinition);
                }
            }
        }
        DrawValidation(regionsError);
        using (new EditorGUI.DisabledScope(GetPopulatedWorldError(worldDefinition) != null))
        {
            if (GUILayout.Button("Place starter towns") && HasConfirmedAction("Place starter towns",
                "Place starter towns in every region with an assigned map in the selected world definition."))
            {
                byte regions = (byte)worldDefinition.RegionMaps.Length;
                for (int i = 0; i < regions; i++)
                {
                    if (worldDefinition.RegionMaps[i] != null)
                    {
                        EditorUtility.DisplayProgressBar("Placing starter towns", $"Region {i + 1}/{regions}...", 0f);
                        PlaceStarterTown(GetHost(), $"{modulePrefix}-{i + 1}", (byte)(i + 1), regions, worldDefinition.RegionMaps[i]);
                    }
                }
            }
        }

        DrawSection("UPLOAD A SINGLE REGION");
        var uploadLabel = InitializePlaceStarterTowns ? "Upload world + towns" : "Upload world";
        var regionError = DrawRegionSelection(worldDefinition, true);
        using (new EditorGUI.DisabledScope(regionError != null))
        {
            if (GUILayout.Button($"{uploadLabel} region {InitializeRegionIndex}") &&
                HasConfirmedAction("Upload region world",
                    $"Upload configuration, static data, and world terrain to region {InitializeRegionIndex}.\nPlace starter towns: {InitializePlaceStarterTowns}.\n\nThis region must not already have terrain uploaded. Its map size must match the other regions.\nAlways test on Staging before updating Early Access.", true))
            {
                var regionCount = (byte)worldDefinition.SizeSqr;
                EditorUtility.DisplayProgressBar("Initializing region", $"Initializing region {InitializeRegionIndex}...", 0f);
                InitializeModule(GetHost(), $"{modulePrefix}-{InitializeRegionIndex}", (byte)InitializeRegionIndex, regionCount, worldDefinition.RegionMaps[InitializeRegionIndex - 1], InitializePlaceStarterTowns);
            }
        }
    }

    private void DrawServicesTab(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Relay", GUILayout.Height(80), GUILayout.Width(0), GUILayout.ExpandWidth(true)))
            {
                StartRelayServer(modulePrefix, worldDefinition, true);
            }

            if (GUILayout.Button("API server", GUILayout.Height(80), GUILayout.Width(0), GUILayout.ExpandWidth(true)))
            {
                StartApiServer(modulePrefix);
            }
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Environment Map", GUILayout.Height(80), GUILayout.Width(0), GUILayout.ExpandWidth(true)))
            {
                StartWorldMapClient_Environment(modulePrefix);
            }

            if (GUILayout.Button("Empire Map", GUILayout.Height(80), GUILayout.Width(0), GUILayout.ExpandWidth(true)))
            {
                StartWorldMapClient_Empire(modulePrefix);
            }
        }

        if (GUILayout.Button("Mob monitors", GUILayout.Height(80)))
        {
            StartMobMonitors(modulePrefix, worldDefinition);
        }

        DrawDivider();
        var delay = EditorGUILayout.ToggleLeft("Delay inter-module messages", IsRelayDelayingMessages);
        if (delay != IsRelayDelayingMessages)
        {
            IsRelayDelayingMessages = delay;
            EditorPrefs.SetBool("ServerSetupDelayRelayMessages", delay);
        }

        using (new EditorGUI.DisabledScope(!IsRelayDelayingMessages))
        {
            var delayMs = Mathf.Max(0, EditorGUILayout.DelayedIntField("Delay (ms)", RelayMessageDelayMs));
            if (delayMs != RelayMessageDelayMs)
            {
                RelayMessageDelayMs = delayMs;
                EditorPrefs.SetInt("ServerSetupRelayMessageDelay", delayMs);
            }
        }
    }

    private void DrawNpcTab(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        DrawSection("NPC EMPIRE");
        NpcEmpireEditorFields.DrawFields();
        if (GUILayout.Button("Form NPC empire"))
            FormNpcEmpire();

        DrawSection("WATCHTOWER PLACEMENT");
        DrawWatchtowerSettings();
        var worldError = GetRegionLayoutError(worldDefinition);
        var placementError = worldError ?? GetWatchtowerSettingsError();
        using (new EditorGUI.DisabledScope(placementError != null))
        {
            if (GUILayout.Button("Place watchtowers") && HasConfirmedAction("Place NPC watchtowers",
                "Form the configured NPC empire and place its watchtowers and territory across the selected world."))
                PlaceWatchtowers(GetHost(), modulePrefix, worldDefinition);
        }
        DrawValidation(placementError);

        DrawSection("CLEAR NPC CONTENT");
        using (new EditorGUI.DisabledScope(worldError != null))
        {
            if (DrawTintedButton("Clear NPC watchtowers & empire…", new Color(1f, 0.65f, 0.65f)) &&
                HasConfirmedAction("Clear NPC watchtowers & empire",
                    "This will delete ALL NPC watchtower buildings, their territory chunks, active sieges, and the NPC empire itself.\n\nThis cannot be undone.",
                    true))
                ClearWatchtowers(GetHost(), modulePrefix, worldDefinition);
        }
        DrawHint("Deletes NPC watchtowers, territory, active sieges, and the NPC empire. Confirmation required.");
    }

    private static bool DrawTintedButton(string label, Color color)
    {
        var oldColor = GUI.backgroundColor;
        try
        {
            GUI.backgroundColor = color;
            return GUILayout.Button(label);
        }
        finally
        {
            GUI.backgroundColor = oldColor;
        }
    }

    private static bool DrawFoldout(string key, string label)
    {
        key = UiPrefsPrefix + key;
        var previous = EditorPrefs.GetBool(key, false);
        var expanded = EditorGUILayout.Foldout(previous, label, true);
        if (expanded != previous)
            EditorPrefs.SetBool(key, expanded);
        return expanded;
    }

    private static void DrawDivider()
    {
        GUILayout.Space(6);
        var rect = EditorGUILayout.GetControlRect(false, 1);
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.3f));
        GUILayout.Space(6);
    }

    private static void DrawSection(string title, bool divider = true)
    {
        if (divider) DrawDivider();
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
    }

    private static void DrawHint(string text)
    {
        EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);
    }

    private static void DrawValidation(string error)
    {
        if (error != null)
            EditorGUILayout.HelpBox(error, MessageType.Info);
    }

    private string DrawRegionSelection(WorldRegionDefinition worldDefinition, bool requireMap)
    {
        var regionCount = Mathf.Max(1, worldDefinition?.RegionMaps?.Length ?? 1);
        InitializeRegionIndex = EditorGUILayout.IntSlider("Region index",
            Mathf.Clamp(InitializeRegionIndex, 1, regionCount), 1, regionCount);
        var error = requireMap ? GetWorldDataError(worldDefinition) : GetRegionListError(worldDefinition);
        if (error == null)
        {
            if (InitializeRegionIndex < 1 || InitializeRegionIndex > worldDefinition.RegionMaps.Length)
                error = $"Choose a region from 1 to {worldDefinition.RegionMaps.Length}.";
            else
            {
                if (requireMap && worldDefinition.RegionMaps[InitializeRegionIndex - 1] == null)
                    error = "No map is assigned to this region in the world definition.";
            }
        }
        DrawValidation(error);
        return error;
    }

    private void DrawWatchtowerSettings()
    {
        var oldEnergy = NpcWatchtowerEnergy;
        NpcWatchtowerEnergy = EditorGUILayout.IntField("Watchtower Energy", NpcWatchtowerEnergy);
        if (oldEnergy != NpcWatchtowerEnergy)
            EditorPrefs.SetInt("ServerSetupNpcWatchtowerEnergy", NpcWatchtowerEnergy);

        var oldUpkeep = NpcWatchtowerUpkeep;
        NpcWatchtowerUpkeep = EditorGUILayout.IntField("Watchtower Upkeep", NpcWatchtowerUpkeep);
        if (oldUpkeep != NpcWatchtowerUpkeep)
            EditorPrefs.SetInt("ServerSetupNpcWatchtowerUpkeep", NpcWatchtowerUpkeep);

        var oldCoverage = CoverageSettingsAssetRef;
        CoverageSettingsAssetRef = (CoverageSettingsAsset)EditorGUILayout.ObjectField("Coverage Settings", CoverageSettingsAssetRef, typeof(CoverageSettingsAsset), false);
        if (oldCoverage != CoverageSettingsAssetRef)
            EditorPrefs.SetString("ServerSetupCoverageSettingsAsset", CoverageSettingsAssetRef ? AssetDatabase.GetAssetPath(CoverageSettingsAssetRef) : "");

        var oldWatchtowerDef = WatchtowerBuildingDefinition;
        WatchtowerBuildingDefinition = (BuildingDefinition)EditorGUILayout.ObjectField("Watchtower Building", WatchtowerBuildingDefinition, typeof(BuildingDefinition), false);
        if (oldWatchtowerDef != WatchtowerBuildingDefinition)
            EditorPrefs.SetString("ServerSetupWatchtowerBuilding", WatchtowerBuildingDefinition ? AssetDatabase.GetAssetPath(WatchtowerBuildingDefinition) : "");
    }

    private static bool HasConfirmedAction(string action, string message, bool alwaysConfirm = false)
    {
        var environment = GetEnvironment();
        if (!alwaysConfirm && environment == ServerEnvironment.Local)
            return true;

        var environmentName = EnvironmentNames[(int)environment];
        return EditorUtility.DisplayDialog($"{action} ({environmentName})", message, action, "Cancel");
    }

    #endregion

    #region Functional Code

    private static ServerEnvironment GetEnvironment()
    {
        var environment = EditorPrefs.GetInt(EnvironmentPrefsKey, (int)ServerEnvironment.Local);
        return environment >= (int)ServerEnvironment.Local && environment <= (int)ServerEnvironment.Release
            ? (ServerEnvironment)environment : ServerEnvironment.Local;
    }

    private static string GetAuthToken()
    {
        var environment = GetEnvironment();
        var token = PlayerPrefs.GetString(UiPrefsPrefix + environment + ".AuthToken", string.Empty).Trim();
        if (string.IsNullOrEmpty(token))
            throw new InvalidOperationException($"Fill in Auth Token for the {EnvironmentNames[(int)environment]} environment in Server Setup before connecting.");
        return token;
    }

    private static void InitializeLocalEnvironment()
    {
        if (!EditorPrefs.HasKey(LocalPrefsPrefix + "Host"))
            EditorPrefs.SetString(LocalPrefsPrefix + "Host", EditorPrefs.GetString("SpacetimeHost"));
        if (!EditorPrefs.HasKey(LocalPrefsPrefix + "ModulePrefix"))
            EditorPrefs.SetString(LocalPrefsPrefix + "ModulePrefix", EditorPrefs.GetString("SpacetimeModulePrefix"));
        if (!EditorPrefs.HasKey(LocalPrefsPrefix + "WorldDefinition"))
            EditorPrefs.SetString(LocalPrefsPrefix + "WorldDefinition", EditorPrefs.GetString("SpacetimeWorldRegionDefinition"));
    }

    private static void SetEnvironment(ServerEnvironment environment)
    {
        InitializeLocalEnvironment();
        EditorPrefs.SetInt(EnvironmentPrefsKey, (int)environment);
        ApplyEnvironment();
    }

    private static void SaveLocalEnvironment(string host, string modulePrefix, string worldDefinitionPath)
    {
        EditorPrefs.SetString(LocalPrefsPrefix + "Host", host);
        EditorPrefs.SetString(LocalPrefsPrefix + "ModulePrefix", modulePrefix);
        EditorPrefs.SetString(LocalPrefsPrefix + "WorldDefinition", worldDefinitionPath);
        ApplyEnvironment();
    }

    private static string GetHost()
    {
        switch (GetEnvironment())
        {
            case ServerEnvironment.Staging: return StagingHost;
            case ServerEnvironment.EarlyAccess: return EarlyAccessHost;
            case ServerEnvironment.Release: return ReleaseHost;
            default: return EditorPrefs.GetString(LocalPrefsPrefix + "Host", EditorPrefs.GetString("SpacetimeHost")).Trim();
        }
    }

    private static string GetModulePrefix()
    {
        switch (GetEnvironment())
        {
            case ServerEnvironment.Staging:
            case ServerEnvironment.EarlyAccess:
                return EarlyAccessModulePrefix;
            case ServerEnvironment.Release:
                return ReleaseModulePrefix;
            default:
                return EditorPrefs.GetString(LocalPrefsPrefix + "ModulePrefix", EditorPrefs.GetString("SpacetimeModulePrefix")).Trim();
        }
    }

    private static string GetWorldDefinitionPath()
    {
        return GetEnvironment() == ServerEnvironment.Local
            ? EditorPrefs.GetString(LocalPrefsPrefix + "WorldDefinition", EditorPrefs.GetString("SpacetimeWorldRegionDefinition"))
            : RemoteWorldDefinitionPath;
    }

    private static void ApplyEnvironment()
    {
        SetActivePreference("SpacetimeHost", GetHost());
        SetActivePreference("SpacetimeModulePrefix", GetModulePrefix());
        SetActivePreference("SpacetimeWorldRegionDefinition", GetWorldDefinitionPath());
    }

    private static void SetActivePreference(string key, string value)
    {
        if (EditorPrefs.GetString(key) != value)
            EditorPrefs.SetString(key, value);
    }

    private static string GetRegionListError(WorldRegionDefinition worldDefinition)
    {
        if (worldDefinition == null)
            return "Select a world definition for actions that use regions.";
        if (worldDefinition.RegionMaps == null || worldDefinition.RegionMaps.Length == 0)
            return "The selected world has no region slots.";
        if (worldDefinition.RegionMaps.Length > byte.MaxValue)
            return "The selected world exceeds the supported 255 regions.";
        return null;
    }

    private static string GetRegionLayoutError(WorldRegionDefinition worldDefinition)
    {
        var error = GetRegionListError(worldDefinition);
        if (error != null) return error;
        return worldDefinition.Size < 1 || worldDefinition.RegionMaps.Length != worldDefinition.SizeSqr
            ? "The world's region slots must match its grid size. Check the world definition."
            : null;
    }

    private static string GetPopulatedWorldError(WorldRegionDefinition worldDefinition)
    {
        var error = GetRegionListError(worldDefinition);
        if (error != null) return error;
        return worldDefinition.RegionMaps.Any(map => map != null)
            ? null : "Assign at least one region map in the world definition.";
    }

    private static string GetWorldDataError(WorldRegionDefinition worldDefinition)
    {
        var error = GetRegionLayoutError(worldDefinition) ?? GetPopulatedWorldError(worldDefinition);
        if (error != null) return error;
        return worldDefinition.ValidateMapSize() ? null : "All assigned region maps must have the same size.";
    }

    private string GetWatchtowerSettingsError()
    {
        return CoverageSettingsAssetRef == null || WatchtowerBuildingDefinition == null
            ? "Assign coverage settings and a watchtower building under NPC > Placement settings."
            : null;
    }

    private void StartServices(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        StartRelayServer(modulePrefix, worldDefinition, false);
        StartApiServer(modulePrefix);
        StartWorldMapClient(modulePrefix);
        if (MagicButtonMobs)
        {
            System.Threading.Thread.Sleep(10); // Otherwise API server may fail to start.
            StartMobMonitors(modulePrefix, worldDefinition);
        }
    }

    private static void UpdateAllStaticData(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        EditorUtility.DisplayProgressBar("Updating static data", "Global module...", 0f);
        var host = GetHost();
        var conn = GetDbConnection(host, $"{modulePrefix}-global");
        StaticDataUpdater.UpdateWithScriptableObjects(conn);
        byte regions = (byte)worldDefinition.RegionMaps.Length;
        for (int i = 0; i < regions; i++)
        {
            EditorUtility.DisplayProgressBar("Updating static data", $"Region {i + 1}/{regions}...", (i + 1) / (float)regions);
            conn = GetDbConnection(host, $"{modulePrefix}-{i + 1}");
            StaticDataUpdater.UpdateWithScriptableObjects(conn);
        }
    }

    private static void GenerateGlobalBindings()
    {
        GenerateBindings("autogen-global", "BitCraft.Global", "global_module");
    }

    private static void GenerateRegionBindings()
    {
        GenerateBindings("autogen", "BitCraft.Spacetime", "game");
    }

    private static void GenerateBindings(string outDir, string ns, string package)
    {
        var p = ProcessHelper.StartProcessNoTerminal("spacetime", $"generate --module-path . --out-dir ../../../Assets/_Project/{outDir} -y --lang=csharp --namespace={ns} --include-private",
            Path.Combine(Application.dataPath, $"../BitCraftServer/packages/{package}"), true, true);
        LogStream(p.StandardOutput, "[STDOUT] ");
        LogStream(p.StandardError, "[STDERR] ");
    }

    private void RunInitialSetup(string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        //Publish all modules before intitalizing them. This prevents a race condition if relay is running
        var regionCount = (byte)worldDefinition.RegionMaps.Length;
        PublishGlobalModule(modulePrefix + "-global", true);

        for (int i = 0; i < regionCount; i++)
        {
            EditorUtility.DisplayProgressBar("Region modules", $"Publishing region {i + 1}/{regionCount}...", 0f);
            PublishRegionModule($"{modulePrefix}-{i + 1}", true);
        }

        //Initialize all modules
        var regionSize = worldDefinition.RegionMaps.First(r => r != null).Size;
        InitializeModule(GetHost(), modulePrefix + "-global", 0, regionCount);
        InitializeGlobalModuleData(modulePrefix, regionCount, regionSize);

        for (int i = 0; i < regionCount; i++)
        {
            EditorUtility.DisplayProgressBar("Region modules", $"Initializing region {i + 1}/{regionCount}...", 0f);
            InitializeRegionInfo(GetHost(), $"{modulePrefix}-{i + 1}", (byte)(i + 1), regionCount, regionSize);
            InitializeModule(GetHost(), $"{modulePrefix}-{i + 1}", (byte)(i + 1), regionCount, worldDefinition.RegionMaps[i], MagicButtonPlaceStarterTowns);
        }

        if (MagicButtonPlaceWatchtowers)
        {
            PlaceWatchtowers(GetHost(), modulePrefix, worldDefinition);
        }

        StartServices(modulePrefix, worldDefinition);
    }

    private static void FormNpcEmpire()
    {
        var host = GetHost();
        var prefix = GetModulePrefix();
        try
        {
            var token = GetAuthToken();
            EditorUtility.DisplayProgressBar("Form NPC Empire", "Connecting to global...", 0.2f);
            T_WorldControllerConnection.ConnectGlobalBlocking(host, prefix, token);
            var globalConn = T_WorldControllerConnection.GlobalConnection;

            EditorUtility.DisplayProgressBar("Form NPC Empire", "Forming empire...", 0.6f);
            bool? empireFormed = null;
            globalConn.Reducers.OnWorldFormNpcEmpire += (ctx, name, iconId, shapeId, color1Id, color2Id) =>
            {
                if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                {
                    Debug.LogError($"[Form NPC Empire] Failed: {reason}");
                    empireFormed = false;
                }
                else
                {
                    Debug.Log($"[Form NPC Empire] NPC empire '{name}' formed successfully.");
                    empireFormed = true;
                }
            };
            NpcEmpireEditorFields.FormEmpire(globalConn.Reducers);

            while (empireFormed == null)
            {
                System.Threading.Thread.Sleep(10);
                globalConn.FrameTick();
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Form NPC Empire] {ex.Message}");
        }
        finally
        {
            T_WorldControllerConnection.Disconnect();
            EditorUtility.ClearProgressBar();
        }
    }

    private static void PublishAndInitializeGlobalModule(string moduleName, int regionCount)
    {
        EditorUtility.DisplayProgressBar("Global module", "Publishing global module...", 0f);
        PublishGlobalModule(moduleName, true);
        EditorUtility.DisplayProgressBar("Global module", "Initializing global module...", 0f);
        InitializeModule(GetHost(), moduleName, 0, (byte)regionCount);
    }

    private static void PublishAndInitializeRegionModules(string moduleNamePrefix, WorldRegionDefinition map, bool placeStarterTowns)
    {
        if (!map.ValidateMapSize())
        {
            throw new Exception("All maps must be the same size");
        }

        int count = map.RegionMaps.Length;
        for (int i = 0; i < count; i++)
        {
            EditorUtility.DisplayProgressBar("Region modules", $"Publishing region {i + 1}/{count}...", 0f);
            PublishRegionModule($"{moduleNamePrefix}-{i + 1}", true);
        }
        var regionSize = map.RegionMaps.First(r => r != null).Size;
        for (int i = 0; i < count; i++)
        {
            EditorUtility.DisplayProgressBar("Region modules", $"Initializing region {i + 1}/{count}...", 0f);
            InitializeRegionInfo(GetHost(), $"{moduleNamePrefix}-{i + 1}", (byte)(i + 1), (byte)count, regionSize);
            InitializeModule(GetHost(), $"{moduleNamePrefix}-{i + 1}", (byte)(i + 1), (byte)count, map.RegionMaps[i], placeStarterTowns);
        }
    }

    private static DbConnection GetDbConnection(string host, string module)
    {
        var token = GetAuthToken();
        bool? connected = null;
        var builder = DbConnection.Builder()
            .WithUri(host)
            .WithDatabaseName(module)
            .WithToken(token)
            .OnConnect((_, _, _) =>
            {
                Log("Connected");
                connected = true;
            })
            .OnDisconnect((_, _) => Log("Disconnected"))
            .OnConnectError(e =>
            {
                Log("Connection error: " + e);
                connected = false;
            });

        var conn = builder.Build();
        while (connected == null)
        {
            System.Threading.Thread.Sleep(10);
            conn.FrameTick();
        }
        if (!connected.Value)
        {
            throw new Exception("Failed to connect to module");
        }

        return conn;
    }

    private static void PublishGlobalModule(string moduleName, bool clear)
    {
        EditorUtility.DisplayProgressBar("Global module", "Publishing global module...", 0f);
        PublishModule(moduleName, Path.Combine(Application.dataPath, "../BitCraftServer/packages/global_module"), clear);
    }

    private static void PublishRegionModules(string moduleNamePrefix, int count, bool clear)
    {
        for (int i = 0; i < count; i++)
        {
            EditorUtility.DisplayProgressBar("Region modules", $"Publishing region {i + 1}/{count}...", (float)i / count);
            PublishRegionModule($"{moduleNamePrefix}-{i + 1}", clear);
        }
    }

    private static void PublishRegionModule(string moduleName, bool clear)
    {
        EditorUtility.DisplayProgressBar("Region module", $"Publishing region module...", 0f);
        PublishModule(moduleName, Path.Combine(Application.dataPath, "../BitCraftServer/packages/game"), clear);
    }

    private static void InitializeRegionInfo(string host, string module, byte regionIndex, byte regionCount, Vector2Int regionSize)
    {
        var args = new object[] { regionSize.x, regionSize.y, regionIndex, regionCount };
        SpacetimeDBWindow.InternalCallReducer("init_region_info", args, host, module);
    }

    private static void InitializeModule(string host, string module, byte regionIndex, byte regionCount, WorldDefinition worldToUpload = null, bool placeStarterTown = false)
    {
        Log($"Initializing module {module}");
        EditorUtility.DisplayProgressBar("Initializing module", $"Initializing module {module}...", 0f);

        var conn = GetDbConnection(host, module);
        StaticDataUpdater.UpdateConfig((reducer, args) => SpacetimeDBWindow.InternalCallReducer(reducer, args, host, module));
        StaticDataUpdater.UpdateWithScriptableObjects(conn);
        if (worldToUpload != null)
        {
            worldToUpload.RegionIndex = regionIndex;
            worldToUpload.RegionCount = regionCount;
            EditorUtility.SetDirty(worldToUpload);

            WorldUploader.GenerateAndUploadWorld(worldToUpload, conn, null, true);

            // By the time `GenerateAndUploadWorld` returns, all of the reducers it requests have completed.
            // We won't use the connection again, so it's safe to close it.
            conn.Disconnect();

            while (SpacetimeDBWindow.HasPendingReducers)
            {
                // I (pgoldman 2025-08-08) suspect that this loop is never entered,
                // because `GenerateAndUploadWorld` submits reducer requests through the `conn`,
                // not through the `SpacetimeDBWindow.blockingQueue`.

                System.Threading.Thread.Sleep(10);
            }
            if (placeStarterTown)
            {
                PlaceStarterTown(host, module, regionIndex, regionCount, worldToUpload);
            }
        }
    }

    private static void InitializeGlobalModuleData(string modulePrefix, byte regionCount, Vector2Int regionSize)
    {
        string host = GetHost();

        List<WorldRegionState> region = new List<WorldRegionState>()
        {
            new WorldRegionState() {
                Id = 0,
                RegionIndex = 0,
                RegionCount = regionCount,
                RegionCountSqrt = (byte)Math.Sqrt(regionCount),
                RegionMinChunkX = 0,
                RegionMinChunkZ = 0,
                RegionHeightChunks = (ushort)regionSize.x,
                RegionWidthChunks = (ushort)regionSize.y,
            }
        };
        SpacetimeDBWindow.InternalCallReducer("import_world_region_state", new object[] { region }, host, $"{modulePrefix}-global");

        var regions = new List<RegionConnectionInfo>();
        var regionSignInParameters = new List<RegionSignInParameters>();

        for (byte i = 1; i <= regionCount; i++)
        {
            regions.Add(new RegionConnectionInfo()
            {
                Id = i,
                Host = host,
                Module = $"{modulePrefix}-{i}",
            });

            regionSignInParameters.Add(new RegionSignInParameters
            {
                RegionId = i,
                IsSigningInBlocked = false,
                MaxSignedInPlayers = 500,
                MaxQueueLength = 2000,
                QueueLengthTolerance = 0,
                GracePeriodSeconds = 480
            });
        }
        SpacetimeDBWindow.InternalCallReducer("import_region_connection_info", new object[] { regions }, host, $"{modulePrefix}-global");
        SpacetimeDBWindow.InternalCallReducer("import_region_sign_in_parameters", new object[] { regionSignInParameters }, host, $"{modulePrefix}-global");
    }

    private static void PlaceStarterTown(string host, string module, byte regionIndex, byte regionCount, WorldDefinition map)
    {
#if BITCRAFT_PRODUCTION
        Debug.LogError("Blueprints are disabled by BITCRAFT_PRODUCTION define. Placing ruined towns will fail");
#endif

        Log("Placing starter town...");
        Log($"  Connecting to {host} - {module}");
        var conn = GetDbConnection(host, module);

        //Calculate region center
        var regionCoord = RegionCoordinates.FromRegionIndex(regionIndex, (byte)Mathf.Sqrt(regionCount));
        var offset = new Vector2Int(regionCoord.X, regionCoord.Z);
        var center = (Vector2Int.one + offset * 2) * map.Size * 32 * 3 / 2;
        var coord = new SmallHexTileMessage(center.x, center.y, Dimensions.OVERWORLD).ToOffsetCoordinates();
        Log($"  Placing ruined town at {new BitCraft.SmallHexTile(coord)}");
        //Flatten ground
        var blueprintJson = BlueprintManager.LoadAsString("Flat (Ruined Town)", true);
        var settingsJson = Newtonsoft.Json.JsonConvert.SerializeObject(BlueprintManager.BlueprintSettings.Default);
        conn.Reducers.BlueprintPlace(coord, blueprintJson, settingsJson, 0, 0);
        //Place building
        conn.Reducers.CheatBuildingPlace(new PlayerProjectSitePlaceRequest(coord, 1989227677, 0, 0));

        for (int i = 0; i < 10; i++)
        {
            System.Threading.Thread.Sleep(50);
            conn.FrameTick();
        }
        conn.Disconnect();
        Log("  Disconnecting");

    }

    private void PlaceWatchtowers(string host, string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        if (CoverageSettingsAssetRef == null)
        {
            Debug.LogError("[PlaceWatchtowers] No CoverageSettingsAsset assigned.");
            return;
        }
        if (WatchtowerBuildingDefinition == null)
        {
            Debug.LogError("[PlaceWatchtowers] No watchtower BuildingDefinition assigned.");
            return;
        }

        var regionCount = worldDefinition.SizeSqr;
        EditorUtility.DisplayProgressBar("Place Watchtowers", "Connecting to modules...", 0f);

        try
        {
            // 1. Connect + subscribe to global + all regions (blocking)
            var token = GetAuthToken();
            T_WorldControllerConnection.InitBlocking(host, modulePrefix, regionCount, token);
            var globalConn = T_WorldControllerConnection.GlobalConnection;

            // 2. Form NPC empire on global using shared editor fields
            EditorUtility.DisplayProgressBar("Place Watchtowers", "Forming NPC empire...", 0.15f);
            var empireName = string.IsNullOrWhiteSpace(NpcEmpireEditorFields.EmpireName)
                ? "" : NpcEmpireEditorFields.EmpireName;
            bool? empireFormed = null;

            globalConn.Reducers.OnWorldFormNpcEmpire += (ctx, name, iconId, shapeId, color1Id, color2Id) =>
            {
                if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                {
                    Debug.LogError($"[PlaceWatchtowers] Failed to form NPC empire: {reason}");
                    empireFormed = false;
                }
                else
                {
                    Debug.Log($"[PlaceWatchtowers] NPC empire '{name}' formed successfully.");
                    empireFormed = true;
                }
            };
            globalConn.Reducers.WorldFormNpcEmpire(
                empireName,
                NpcEmpireEditorFields.IconId,
                NpcEmpireEditorFields.ShapeId,
                NpcEmpireEditorFields.Color1Id,
                NpcEmpireEditorFields.Color2Id
            );

            while (empireFormed == null)
            {
                System.Threading.Thread.Sleep(10);
                globalConn.FrameTick();
            }
            if (empireFormed != true) return;

            // 4. Run CoverageDistribution
            EditorUtility.DisplayProgressBar("Place Watchtowers", "Computing watchtower coverage...", 0.3f);
            var coverage = new CoverageDistribution();
            coverage.Settings = CoverageSettingsAssetRef.CloneSettings();
            // Set bounds large enough to cover the entire world
            coverage.AreaBounds = new Bounds(Vector3.zero, new Vector3(1000000, 1000, 1000000));
            coverage.Calculate();

            if (coverage.EmpireTree == null || coverage.EmpireTree.AllNodes.Count == 0)
            {
                Debug.LogWarning("[PlaceWatchtowers] CoverageDistribution produced no watchtower positions.");
                return;
            }

            Debug.Log($"[PlaceWatchtowers] Coverage generated {coverage.EmpireTree.AllNodes.Count} watchtower positions.");

            // 5. Group by region and upload (mirrors T_BuildingPlacementPanel.PlaceNpcWatchtowers)
            EditorUtility.DisplayProgressBar("Place Watchtowers", "Uploading watchtower placements...", 0.6f);
            var tree = coverage.EmpireTree;
            var landChunks = coverage.LandChunksSet;
            var buildingDescId = WatchtowerBuildingDefinition.BuildingDetails.Id;
            // ignoreBiomes=true, so biomes list is irrelevant; pass empty
            var biomes = new List<int>();

            var perRegion = new Dictionary<int, (List<OffsetCoordinatesSmallMessage> positions, List<List<ulong>> chunkIndexLists)>();
            var skippedCount = 0;

            foreach (var empire in tree.AllNodes)
            {
                if (!empire.OwnedChunks.Any(c => landChunks.Contains(c)))
                    continue;

                if (!T_PlacementUtilities.FindRegionIdForLocation(empire.WorldPosition, out var regionId, out _))
                {
                    skippedCount++;
                    continue;
                }

                if (!perRegion.ContainsKey(regionId))
                    perRegion[regionId] = (new List<OffsetCoordinatesSmallMessage>(), new List<List<ulong>>());

                var smallHex = SmallHexTile.FromPosition(empire.WorldPosition, Dimensions.OVERWORLD);
                OffsetCoordinatesSmallMessage pos = smallHex;
                perRegion[regionId].positions.Add(pos);

                var chunkIndexes = new List<ulong>();
                foreach (var chunk in empire.OwnedChunks)
                {
                    var chunkCoord = new ChunkCoordinates((short)chunk.x, (short)chunk.y, Dimensions.OVERWORLD);
                    chunkIndexes.Add(chunkCoord.ChunkIndex);
                }
                perRegion[regionId].chunkIndexLists.Add(chunkIndexes);
            }

            var totalPositions = perRegion.Values.Sum(r => r.positions.Count);
            var totalChunks = perRegion.Values.Sum(r => r.chunkIndexLists.Sum(c => c.Count));
            Debug.Log($"[PlaceWatchtowers] Placing {totalPositions} watchtowers with {totalChunks} territory chunks across {perRegion.Count} region(s)" +
                      (skippedCount > 0 ? $", skipped {skippedCount} out-of-bounds" : ""));

            var completedRegions = 0;
            foreach (var kvp in perRegion)
            {
                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(kvp.Key, out var connMan))
                {
                    Debug.LogError($"[PlaceWatchtowers] No connection for region {kvp.Key}");
                    continue;
                }

                EditorUtility.DisplayProgressBar("Place Watchtowers",
                    $"Uploading to region {kvp.Key} ({kvp.Value.positions.Count} watchtowers)...",
                    0.6f + 0.35f * (completedRegions / (float)perRegion.Count));

                var db = connMan.Connection as DbConnection;
                bool? regionDone = null;

                db.Reducers.OnWorldPlaceNpcWatchtowers += (ctx, positions, chunks, energy, upkeep, descId, b, dryRun, logRes, cl, ib, ic, idr) =>
                {
                    if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                        Debug.LogError($"[PlaceWatchtowers] Region {kvp.Key} failed: {reason}");
                    else
                        Debug.Log($"[PlaceWatchtowers] Region {kvp.Key}: {kvp.Value.positions.Count} watchtowers placed.");
                    regionDone = true;
                };

                // Hardcoded flags: dryRun=false, logResults=false, clearAndLevel=true, ignoreBiomes=true, ignoreClaims=true, ignoreDimensionRules=true
                db.Reducers.WorldPlaceNpcWatchtowers(
                    kvp.Value.positions,
                    kvp.Value.chunkIndexLists,
                    NpcWatchtowerEnergy,
                    NpcWatchtowerUpkeep,
                    buildingDescId,
                    biomes,
                    false, // dryRun
                    false, // logResults
                    true,  // clearAndLevelGround
                    true,  // ignoreBiomes
                    true,  // ignoreClaims
                    true   // ignoreDimensionRules
                );

                while (regionDone == null)
                {
                    System.Threading.Thread.Sleep(10);
                    db.FrameTick();
                }
                completedRegions++;
            }

            Debug.Log($"[PlaceWatchtowers] Done. {totalPositions} watchtowers placed across {perRegion.Count} region(s).");
        }
        catch (Exception e)
        {
            Debug.LogError($"[PlaceWatchtowers] Error: {e}");
        }
        finally
        {
            T_WorldControllerConnection.Disconnect();
            EditorUtility.ClearProgressBar();
        }
    }

    private void ClearWatchtowers(string host, string modulePrefix, WorldRegionDefinition worldDefinition)
    {
        var regionCount = worldDefinition.SizeSqr;
        EditorUtility.DisplayProgressBar("Clear Watchtowers", "Connecting to modules...", 0f);

        try
        {
            var token = GetAuthToken();
            T_WorldControllerConnection.InitBlocking(host, modulePrefix, regionCount, token);
            var globalConn = T_WorldControllerConnection.GlobalConnection;

            EditorUtility.DisplayProgressBar("Clear Watchtowers", "Finding NPC empire...", 0.2f);

            var npcEmpire = globalConn.Db.EmpireState.Iter()
                .FirstOrDefault(e => e.OwnerType == EmpireOwnerType.Npc);

            if (npcEmpire == null)
            {
                Debug.LogWarning("[ClearWatchtowers] No NPC empire found, nothing to clear.");
                return;
            }

            // Group watchtower entity IDs by region
            var nodesByRegion = new Dictionary<int, List<ulong>>();
            var nodes = globalConn.Db.EmpireNodeState.EmpireEntityId.Filter(npcEmpire.EntityId);
            int totalNodes = 0;

            foreach (var node in nodes)
            {
                SmallHexTile tile = node.Location;
                if (T_PlacementUtilities.FindRegionIdForLocation(tile.ToCenterPosition(), out int regionId, out _))
                {
                    if (!nodesByRegion.TryGetValue(regionId, out var list))
                    {
                        list = new List<ulong>();
                        nodesByRegion[regionId] = list;
                    }
                    list.Add(node.EntityId);
                }
                totalNodes++;
            }

            Debug.Log($"[ClearWatchtowers] Clearing {totalNodes} watchtowers across {nodesByRegion.Count} region(s) and NPC empire {npcEmpire.EntityId}");

            // 1) Clear global empire state (nodes, chunks, sieges, empire)
            EditorUtility.DisplayProgressBar("Clear Watchtowers", "Clearing global empire state...", 0.4f);
            bool? globalDone = null;
            globalConn.Reducers.OnWorldClearNpcEmpire += (ctx) =>
            {
                if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                    Debug.LogError($"[ClearWatchtowers] Global clear failed: {reason}");
                else
                    Debug.Log("[ClearWatchtowers] Global empire state cleared.");
                globalDone = true;
            };
            globalConn.Reducers.WorldClearNpcEmpire();

            while (globalDone == null)
            {
                System.Threading.Thread.Sleep(10);
                globalConn.FrameTick();
            }

            // 2) Clear building entities per region
            var completedRegions = 0;
            foreach (var kvp in nodesByRegion)
            {
                if (!T_WorldControllerConnection.SpacetimeDbNetworkManager.TryGetRegionConnection(kvp.Key, out var connMan))
                {
                    Debug.LogError($"[ClearWatchtowers] No connection for region {kvp.Key}");
                    continue;
                }

                EditorUtility.DisplayProgressBar("Clear Watchtowers",
                    $"Clearing region {kvp.Key} ({kvp.Value.Count} buildings)...",
                    0.5f + 0.45f * (completedRegions / (float)nodesByRegion.Count));

                var db = connMan.Connection as BitCraft.Spacetime.DbConnection;
                bool? regionDone = null;
                db.Reducers.OnWorldClearNpcWatchtowers += (ctx, entityIds) =>
                {
                    if (ctx.Event.Status is SpacetimeDB.Status.Failed(var reason))
                        Debug.LogError($"[ClearWatchtowers] Region {kvp.Key} clear failed: {reason}");
                    else
                        Debug.Log($"[ClearWatchtowers] Region {kvp.Key}: {kvp.Value.Count} buildings cleared.");
                    regionDone = true;
                };
                db.Reducers.WorldClearNpcWatchtowers(kvp.Value);

                while (regionDone == null)
                {
                    System.Threading.Thread.Sleep(10);
                    db.FrameTick();
                }
                completedRegions++;
            }

            Debug.Log($"[ClearWatchtowers] Done. Cleared {totalNodes} watchtowers across {nodesByRegion.Count} region(s).");
        }
        catch (Exception e)
        {
            Debug.LogError($"[ClearWatchtowers] Error: {e}");
        }
        finally
        {
            T_WorldControllerConnection.Disconnect();
            EditorUtility.ClearProgressBar();
        }
    }

    private static void PublishModule(string moduleName, string path, bool clear)
    {
        Log("Publishing module " + moduleName);
        string args = $"publish {(clear ? "-c " : "")}-y --break-clients -s={GetHost()} {moduleName}";
        if (GetEnvironment() == ServerEnvironment.Local)
        {
            using (var build = ProcessHelper.StartProcessNoTerminal("cargo",
                "build --locked --target wasm32-unknown-unknown --profile dev-fast --target-dir target", path, true, true))
            {
                LogStream(build.StandardOutput, "[STDOUT] ");
                LogStream(build.StandardError, "[STDERR] ");
                build.WaitForExit();
                if (build.ExitCode != 0)
                    throw new Exception($"Failed to build module {moduleName} (exit code {build.ExitCode}).");
            }

            const string wasmPath = "target/wasm32-unknown-unknown/dev-fast/bitcraft_spacetimedb.wasm";
            if (!File.Exists(Path.Combine(path, wasmPath)))
                throw new FileNotFoundException("Built module artifact not found.", Path.Combine(path, wasmPath));
            args += $" --bin-path \"{wasmPath}\"";
        }
        var p = ProcessHelper.StartProcessNoTerminal("spacetime", args, path, true, true);
        LogStream(p.StandardOutput, "[STDOUT] ");
        LogStream(p.StandardError, "[STDERR] ");
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            Debug.LogError("Failed to publish module");
            throw new Exception();
        }
    }

    private static void LogStream(StreamReader sr, string prefix)
    {
        Task.Run(() =>
        {
            while (!sr.EndOfStream)
            {
                Log(prefix + sr.ReadLine());
            }
        });
    }

    public void StartRelayServer(string moduleNamePrefix, WorldRegionDefinition def, bool useMessageDelay)
    {
        Log("Starting relay server");
        string path = Path.Combine(Application.dataPath, "../RelayServer");
        string host = GetHost();
        string delay = (useMessageDelay && IsRelayDelayingMessages) ? $"--MessageDelay={RelayMessageDelayMs.ToString()}" : "";
        string args = $"--GlobalModule:Id=0 --GlobalModule:Host={host} --GlobalModule:Module={moduleNamePrefix}-global {delay}";
        Log("  Args: " + args);

        ProcessHelper.StartTerminalProcess("dotnet", $"run {args}", path);
    }

    public static void StartApiServer(string moduleNamePrefix)
    {
        Log("Starting API server");
        string path = Path.Combine(Application.dataPath, "../ApiServer");
        string host = GetHost();
        string args = $"--urls=http://localhost:8080 --GlobalModuleUri={host} --GlobalModuleName={moduleNamePrefix}-global";
        Log("  Args: " + args);

        ProcessHelper.StartTerminalProcess("dotnet", $"run {args}", path);
    }

    public static void StartWorldMapClient(string moduleNamePrefix)
    {
        StartWorldMapClient_Environment(moduleNamePrefix);
        StartWorldMapClient_Empire(moduleNamePrefix);
    }

    public static void StartWorldMapClient_Environment(string moduleNamePrefix)
    {
        StartWorldMapClient(moduleNamePrefix, "EnvironmentMapperClient");
    }

    public static void StartWorldMapClient_Empire(string moduleNamePrefix)
    {
        StartWorldMapClient(moduleNamePrefix, "EmpireMapperClient");
    }

    private static void StartWorldMapClient(string moduleNamePrefix, string clientName)
    {
        Log($"Building WorldMapClientCommon + {clientName}…");

        // 1) Path to the shared “WorldMapClientCommon” class‐library folder (under WorldMapClient/)
        var commonFolder = Path.GetFullPath(
            Path.Combine(Application.dataPath, "../WorldMapClient/WorldMapClientCommon")
        );

        // 2) Path to the mapper client (the EXE project, also under WorldMapClient/)
        var projectFolder = Path.GetFullPath(
            Path.Combine(Application.dataPath, $"../WorldMapClient/{clientName}")
        );

        // Build both projects (Release). Class‐library will build without needing a Main.
        if (!InvokeDotnetBuild(commonFolder))
        {
            Log("Failed to build WorldMapClientCommon. Aborting launch.");
            return;
        }
        if (!InvokeDotnetBuild(projectFolder))
        {
            Log($"Failed to build {clientName}. Aborting launch.");
            return;
        }

        Log($"Build succeeded. Launching {clientName}…");

        // Now run the compiled DLL directly
        var host = GetHost();
        var dllPath = Path.Combine(
            projectFolder,
            "bin", "Release", "net8.0", $"{clientName}.dll"
        );

#if UNITY_EDITOR_OSX
        // macOS: write a .command script and run it in Terminal through an AppleScript file. Using files avoids nesting
        // quotes through osascript (paths like persistentDataPath contain spaces).
        var runArgs = $"--GlobalServer={host} GlobalModule={moduleNamePrefix}-global LocalFilePath={ShellQuote(Application.persistentDataPath)}";
        var tempFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp"));
        var scriptPath = Path.Combine(tempFolder, $"{clientName}.command");
        File.WriteAllText(scriptPath,
            "#!/bin/sh\n" +
            $"export PATH={ShellQuote(ProcessHelper.GetUserPath())}\n" +
            $"cd {ShellQuote(projectFolder)}\n" +
            $"DOTNET_USE_POLLING_FILE_WATCHER=1 dotnet {ShellQuote(dllPath)} {runArgs}\n");
        Process.Start("/bin/chmod", $"+x \"{scriptPath}\"").WaitForExit();

        // Open a new tab if a Terminal window already exists, otherwise use the window Terminal opens.
        // Cmd+T goes through System Events, which needs Accessibility permission; without it we fall back to a new window.
        var shellCommand = AppleScriptQuote(ShellQuote(scriptPath));
        var appleScriptPath = Path.Combine(tempFolder, $"{clientName}.applescript");
        File.WriteAllText(appleScriptPath,
            "tell application \"Terminal\"\n" +
            "    if not (exists window 1) then\n" +
            "        reopen\n" +
            "        activate\n" +
            $"        do script {shellCommand} in window 1\n" +
            "    else\n" +
            "        activate\n" +
            "        try\n" +
            "            tell application \"System Events\" to tell process \"Terminal\" to keystroke \"t\" using command down\n" +
            "            delay 0.3\n" +
            $"            do script {shellCommand} in window 1\n" +
            "        on error\n" +
            $"            do script {shellCommand}\n" +
            "        end try\n" +
            "    end if\n" +
            "end tell\n");
        // Wait so back-to-back launches (Start All Mapper Clients) don't race on the new tab
        Process.Start("/usr/bin/osascript", $"\"{appleScriptPath}\"").WaitForExit();
#else
        var runArgs = $"--GlobalServer={host} GlobalModule={moduleNamePrefix}-global LocalFilePath=\"{Application.persistentDataPath}\"";

        // Windows: open cmd.exe with /K so the window stays open, run “dotnet <dllPath> <args>”
        var escapedDllWin = dllPath.Replace("\"", "\"\"");
        var cmdArgs = $"/K set DOTNET_USE_POLLING_FILE_WATCHER=1&& dotnet \"{escapedDllWin}\" {runArgs}";

        var psiWin = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = cmdArgs,
            WorkingDirectory = projectFolder,
            UseShellExecute = true
        };
        Process.Start(psiWin);
#endif
    }

    /// <summary>
    /// Runs “dotnet build -c Release” in the given folder, waits for exit, and returns true if exit code == 0.
    /// </summary>
    private static bool InvokeDotnetBuild(string projectFolder)
    {
        var psi = new ProcessStartInfo
        {
#if UNITY_EDITOR_OSX
            FileName = "/bin/sh",
            Arguments = "-c \"dotnet build -c Release\"",
#else
            FileName = "dotnet",
            Arguments = "build -c Release",
#endif
            WorkingDirectory = projectFolder,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
#if UNITY_EDITOR_OSX
        psi.EnvironmentVariables["PATH"] = ProcessHelper.GetUserPath();
#endif

        var output = new StringBuilder();
        using var proc = new Process { StartInfo = psi };
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data != null) lock (output) output.AppendLine(e.Data); };
        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();

        proc.WaitForExit();
        if (proc.ExitCode != 0)
        {
            Debug.LogError($"dotnet build failed in {projectFolder} (exit code {proc.ExitCode}):\n{output}");
        }
        return proc.ExitCode == 0;
    }

#if UNITY_EDITOR_OSX
    private static string ShellQuote(string s) => "'" + s.Replace("'", "'\\''") + "'";
    private static string AppleScriptQuote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
#endif

    public static void StartMobMonitors(string moduleNamePrefix, WorldRegionDefinition def)
    {
        EditorUtility.DisplayProgressBar("Mob monitors", $"Building mob monitor...", 0f);
        BuildMobMonitor();

        EditorUtility.DisplayProgressBar("Mob monitors", $"Starting mob monitors...", 0.5f);
        string module = $"{moduleNamePrefix}-global";
        string host = GetHost();
        for (int i = 0; i < def.RegionMaps.Length; i++)
        {
            if (def.RegionMaps[i] == null)
            {
                continue;
            }
            int regionId = i + 1;
            RunMobMonitor(host, module, regionId, false);
            //RunMobMonitor(host, module, regionId, true);
        }
    }

    public static void BuildMobMonitor()
    {
        Log("Building mob monitor");
        var path = $"{Application.dataPath}/../MobMonitorClient";
        using var p = ProcessHelper.StartProcessNoTerminal("dotnet", "build", path, true, true);
        LogStream(p.StandardOutput, "[STDOUT] ");
        LogStream(p.StandardError, "[STDERR] ");
        p.WaitForExit();
        if (p.ExitCode != 0)
        {
            throw new Exception("Failed to build mob monitor");
        }
        Log("  Done");
    }

    public static void RunMobMonitor(string host, string module, int regionId, bool interior = false)
    {
        var path = $"{Application.dataPath}/../MobMonitorClient";
        string arg = $"{regionId} -server {host} -global-module {module}";
        if (interior)
        {
            arg += " -interior";
        }
        var args = $"run --project {path}/MobMonitorClient.csproj --no-build {arg}";
        Log("Running mob monitor");
        Log("  Args: " + arg);
        ProcessHelper.StartTerminalProcess("dotnet", args, path);
    }

    private static void Log(object message)
    {
        Debug.Log($"[{DateTime.Now:HH:mm:ss}] {message}");
    }

    #endregion
}