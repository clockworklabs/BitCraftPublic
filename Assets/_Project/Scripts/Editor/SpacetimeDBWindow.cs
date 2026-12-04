using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using BitCraft.Json;
using BitCraft.WorldGeneration_4_0;
using System.Threading.Tasks;
using System.Collections.Concurrent;
using System.Threading;
using SpacetimeDB;
using BitCraft.Spacetime;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.IO;
using System.Net;
using System.Text;
using ThreadInterruptedException = System.Threading.ThreadInterruptedException;
using MS.Shell.Editor;
using UnityEditor.SearchService;
using Unity.Mathematics;

public class SpacetimeDBWindow : EditorWindow
{
    [MenuItem("BitCraft/SpacetimeDB Manager", priority = 1)]
    public static void OpenSpacetimeDBWindow()
    {
        EditorWindow.GetWindow<SpacetimeDBWindow>("Spacetime DB");
    }

    [MenuItem("BitCraft/Delete Local World")]
    public static void DeleteLocalWorld()
    {
        DeleteLocalWorld("bitcraft");
    }

    public static void DeleteLocalWorld(string moduleName)
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Can't delete world in play mode");
            return;
        }

        if (EditorUtility.DisplayDialog("Delete local world?", $"Are you sure you want to delete the world that's on your LOCALHOST server? Module name: {moduleName}", "Delete", "Cancel"))
        {
            InternalCallReducer("dev_delete_world", new object[] { }, "ws://localhost:3000");
        }
    }

    private static string GetHost()
    {
        return EditorPrefs.GetString("SpacetimeHost", "http://localhost:3000").Trim();
    }

    private static string GetDatabase()
    {
        return EditorPrefs.GetString("SpacetimeModuleName", "bitcraft").Trim();
    }

    private static string GetWorldDefinitionPath()
    {
        return EditorPrefs.GetString("SpacetimeWorldDefinition", "Assets/_Project/Tools/WorldGeneration4.0/Definitions/BigWorld/Spacetime12x12.asset");
    }

    public struct ReducerCall
    {
        public string hostName;
        public string moduleName;
        public string reducerName;
        public string jsonData;
        public string authToken;
    }

    private static Thread sendThread;
    // The reducer that we're currently sending using the sendThread
    private static string sendThreadReducer;
    private static string reducerHostName;
    private static string reducerModuleName;
    private static BlockingCollection<ReducerCall> blockingQueue = new BlockingCollection<ReducerCall>();
    public static bool HasPendingReducers => blockingQueue.Count > 0 || sendThreadReducer != null;
    private static bool CreateCacheFileForGitHubActions = false;
    private static string GithubActionCacheFilepath => Path.Combine(Application.dataPath, "GitHubActionsInitWorldData.cache");

    static void SendThreadFunc()
    {
        while (true)
        {
            if (Thread.CurrentThread != sendThread)
            {
                break;
            }

            var value = blockingQueue.Take();
            try
            {
                sendThreadReducer = value.reducerName;
                var token = string.IsNullOrEmpty(value.authToken) ? null : value.authToken;
                if (!HttpRequestUtil.CallReducer(value.hostName, value.moduleName, value.reducerName, value.jsonData, token))
                {
                    Debug.LogError($"Error calling reducer `{value.reducerName}`. Check `spacetime logs` for additional details.");
                }
                sendThreadReducer = null;
            }
            catch (ThreadInterruptedException)
            {
                // We don't reset sendThreadReducer here because this can happen if our thread has been replaced.
                Debug.LogWarning($"Reducer execution interrupted, response will not be reported: {value.reducerName}");
            }
            catch (System.Exception e)
            {
                sendThreadReducer = null;
                Debug.LogError($"Error calling reducer `{value.reducerName}` with parameters `{value.jsonData}`");
                if (e is System.Net.WebException we)
                {
                    try
                    {
                        var stream = we.Response.GetResponseStream();
                        var reader = new StreamReader(stream);
                        var responseFromServer = reader.ReadToEnd();
                        Debug.LogError("Reducer error: " + responseFromServer);
                    }
                    catch (System.Exception e2)
                    {
                        Debug.LogError($"Failed to retrieve deducer error: {e2.Message}\r\n{e2.StackTrace}");
                    }
                }
                else
                {
                    Debug.LogException(e);
                }
            }
        }
    }

    public static bool IsModuleReachable()
    {
        reducerHostName = GetHost();
        reducerModuleName = GetDatabase();
        var address = HttpRequestUtil.GetDatabaseAddress(reducerHostName, reducerModuleName);
        if (string.IsNullOrEmpty(address))
        {
            return false;
        }

        Debug.Log($"Module is reachable. Db address: {address}.");
        return true;
    }

    public static void CallReducer(string reducerName, params object[] args)
    {
        InternalCallReducer(reducerName, args);
    }

    public static void LaunchBotClient(int wandererCount, int gathererCount, int crafterCount, int wildernessBuilderCount, int circlePaverCount)
    {
        var path = $"{Application.dataPath}/../BotClient";
        var arg = $"--Server={EditorPrefs.GetString("SpacetimeHost")} Module={EditorPrefs.GetString("SpacetimeModuleName")} " +
                  $"WandererCount={wandererCount} GathererCount={gathererCount} CrafterCount={crafterCount} " +
                  $"WildernessBuilderCount={wildernessBuilderCount} CirclePaverCount={circlePaverCount}";
        ProcessHelper.StartTerminalProcess("dotnet", $"run --project BotClient.csproj {arg}", path);
    }

    public static void LaunchWorldMapClient_EmpireMapper()
    {
        ServerSetupWindow.StartWorldMapClient_Empire(EditorPrefs.GetString("SpacetimeModuleName"));
    }

    public static void LaunchWorldMapClient_EnvironmentMapper()
    {
        ServerSetupWindow.StartWorldMapClient_Environment(EditorPrefs.GetString("SpacetimeModuleName"));
    }

    public static void InternalCallReducer(string reducerName, object[] args, string host = null, string moduleName = null)
    {
        if (string.IsNullOrEmpty(host))
        {
            host = GetHost();
        }

        if (string.IsNullOrEmpty(moduleName))
        {
            moduleName = GetDatabase();
        }

        string authToken;
        try
        {
            authToken = BitCraft.UserPrefs.AuthToken;
        }
        catch
        {
            // TODO: this keeps firing, something about authtoken loading may be broken.
            authToken = null;
            Debug.LogWarning("Failed to load auth token. New identity will be generated");
        }

        blockingQueue.Add(new ReducerCall
        {
            hostName = host,
            moduleName = moduleName,
            reducerName = reducerName,
            authToken = authToken,
            jsonData = Newtonsoft.Json.JsonConvert.SerializeObject(args, WorldUploader.JsonSettings),
        });

        // Do not call this in Play Mode because it would decrease performance
        if (CreateCacheFileForGitHubActions && !Application.isPlaying)
        {
            Dictionary<string, object> obj = new Dictionary<string, object>();
            obj["fn"] = reducerName;
            obj["args"] = args;

            // This file will be used by BitCraft GitHub Actions to automatically publish the data.
            // - See https://github.com/clockworklabs/BitCraft/actions
            // Manually copy this file to `BitCraft/packages/game/WorldGeneration4.0/Data/GitHubActionsInitWorldData.cache` in the corresponding server PR.
            // Note that the file `BitCraft/Assets/GitHubActionsInitWorldData.cache` is not used unless it is copied to BitCraft repository.
            File.AppendAllLines(GithubActionCacheFilepath, new List<string> { Newtonsoft.Json.JsonConvert.SerializeObject(obj, WorldUploader.JsonSettings) });
        }

        reducerHostName = GetHost();
        reducerModuleName = GetDatabase();

        if (sendThread == null)
        {
            sendThread = new Thread(SendThreadFunc);
            sendThread.IsBackground = true;
            sendThread.Start();
        }
    }

    private void OnBecameVisible() //Awake is inconsistent
    {
        EditorApplication.playModeStateChanged -= EditorApplication_playModeStateChanged;
        EditorApplication.playModeStateChanged += EditorApplication_playModeStateChanged;
    }

    private void EditorApplication_playModeStateChanged(PlayModeStateChange obj)
    {
        //Don't enter play mode if there are pending reducers
        if (obj == PlayModeStateChange.ExitingEditMode && HasPendingReducers)
        {
            EditorUtility.DisplayDialog("Can't enter play mode", "Spacetime DB window is still executing reducers.\r\nEntering play mode now would cancel them and likely corrupt server.\r\n" +
                "Please wait for reducers to finish executing before entering play mode", "OK");
            EditorApplication.isPlaying = false;
        }
    }

    private void OnDestroy()
    {
        EditorApplication.playModeStateChanged -= EditorApplication_playModeStateChanged;
    }

    private void OnGUI()
    {
        var host = EditorGUILayout.TextField("Host", GetHost());
        var database = EditorGUILayout.TextField("Database", GetDatabase());
        var worldDefinition = (WorldDefinition)EditorGUILayout.ObjectField(AssetDatabase.LoadAssetAtPath<WorldDefinition>(GetWorldDefinitionPath()), typeof(WorldDefinition), false);

        EditorPrefs.SetString("SpacetimeHost", host.Trim());
        EditorPrefs.SetString("SpacetimeModuleName", database.Trim());
        EditorPrefs.SetString("SpacetimeWorldDefinition", worldDefinition ? AssetDatabase.GetAssetPath(worldDefinition) : string.Empty);

        GUILayout.Space(10);

        GUILayout.Label($"Queued Messages: {blockingQueue.Count}");
        GUILayout.Label($"Current Reducer: {sendThreadReducer ?? "None"}");
        bool hasPendingReducers = HasPendingReducers;
        hasUnsavedChanges = hasPendingReducers; //This will pop up a dialog if user tries to close the window while there are pending reducers
        if (hasPendingReducers)
        {
            saveChangesMessage = "There are still pending reducers. If you close Spacetime DB window they may not get execured and may corrupt your server. Are you sure you want to continue?";
            var warningStyle = new GUIStyle(GUI.skin.label);
            warningStyle.normal.textColor = Color.red;
            warningStyle.hover.textColor = Color.red;
            GUILayout.Label("Reducers are still being executed!", warningStyle);

            if (GUILayout.Button("Clear Queue and Interrupt Current Reducer"))
            {
                var userResponse = EditorUtility.DisplayDialog(
                    "Confirm Action",
                    "Are you sure you want to cancel the world upload? This will likely result in a currupted world.",
                    "Accept",
                    "Cancel");
                if (userResponse)
                {
                    while (blockingQueue.TryTake(out _)) { }
                }

                if (sendThread != null)
                {
                    sendThread.Interrupt();
                    sendThread = null;
                }
            }
        }
        else
        {
            GUILayout.Label("All reducers have been sent, this window is safe to close.");
        }

        GUILayout.Space(10);
        GUILayout.Label("Upload specific");

        if (GUILayout.Button("ONLY Config"))
        {
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateConfig((reducer, args) => InternalCallReducer(reducer, args));
        }

        if (GUILayout.Button("ONLY Static Data"))
        {
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateWithScriptableObjects((reducer, args) => InternalCallReducer(reducer, args));
        }

        GUILayout.Space(10);

        if (GUILayout.Button("ONLY Dev Island"))
        {
            CallReducer("generate_dev_island");
        }

        if (GUILayout.Button("ONLY Flat World"))
        {
            CallReducer("generate_flat_world");
        }

        if (GUILayout.Button("ONLY Worldgen World"))
        {
            GenerateAndUploadWorld(worldDefinition, true);
        }

        GUILayout.Space(10);
        GUILayout.Label("Upload everything");

        if (GUILayout.Button("Dev Island"))
        {
            CreateCacheFileForGitHubActions = true;
            File.Delete(GithubActionCacheFilepath);
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateConfig((reducer, args) => InternalCallReducer(reducer, args));
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateWithScriptableObjects((reducer, args) => InternalCallReducer(reducer, args));
            CallReducer("generate_dev_island");
        }

        if (GUILayout.Button("Flat World"))
        {
            CreateCacheFileForGitHubActions = true;
            File.Delete(GithubActionCacheFilepath);
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateConfig((reducer, args) => InternalCallReducer(reducer, args));
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateWithScriptableObjects((reducer, args) => InternalCallReducer(reducer, args));
            CallReducer("generate_flat_world");
        }

        if (GUILayout.Button("Worldgen World"))
        {
            /*
            if (!IsModuleReachable())
            {
                Debug.LogError("Aborting world generation and upload. Host and module are not reachable.");
                return;
            }
            */
            CreateCacheFileForGitHubActions = true;
            File.Delete(GithubActionCacheFilepath);
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateConfig((reducer, args) => InternalCallReducer(reducer, args));
            BitCraft.WorldGeneration_4_0.StaticDataUpdater.UpdateWithScriptableObjects((reducer, args) => InternalCallReducer(reducer, args));
            GenerateAndUploadWorld(worldDefinition, true);
        }

        GUILayout.Space(10);
        if (GUILayout.Button("Despawn overworld mobs"))
        {
            SpacetimeService.conn.Reducers.AdminDespawnOverworldEnemies();
        }

        GUILayout.Space(10);
        EditorPrefs.SetBool("BotsFoldout", EditorGUILayout.Foldout(EditorPrefs.GetBool("BotsFoldout", true), "Bots"));
        if (EditorPrefs.GetBool("BotsFoldout", true))
        {
            EditorPrefs.SetInt("WandererCount", EditorGUILayout.IntField("Wanderers", EditorPrefs.GetInt("WandererCount", 1)));
            EditorPrefs.SetInt("GathererCount", EditorGUILayout.IntField("Gatherers", EditorPrefs.GetInt("GathererCount", 1)));
            EditorPrefs.SetInt("CrafterCount", EditorGUILayout.IntField("Crafters", EditorPrefs.GetInt("CrafterCount", 1)));
            EditorPrefs.SetInt("WildernessBuilderCount", EditorGUILayout.IntField("Wilderness builders", EditorPrefs.GetInt("WildernessBuilderCount", 1)));
            EditorPrefs.SetInt("CirclePaverCount", EditorGUILayout.IntField("Circle pavers", EditorPrefs.GetInt("CirclePaverCount", 1)));
        }

        if (GUILayout.Button("Run"))
        {
            LaunchBotClient(EditorPrefs.GetInt("WandererCount", 1),
                            EditorPrefs.GetInt("GathererCount", 1),
                            EditorPrefs.GetInt("CrafterCount", 1),
                            EditorPrefs.GetInt("WildernessBuilderCount", 1),
                            EditorPrefs.GetInt("CirclePaverCount", 1));
        }

        GUILayout.Space(10);
        GUILayout.Label("World Map Client");
        if (GUILayout.Button("Run"))
        {
            LaunchWorldMapClient_EnvironmentMapper();
            LaunchWorldMapClient_EmpireMapper();
        }

        GUILayout.Space(10);
        GUILayout.Label("Misc");

        if (GUILayout.Button("Generate Worldgen Cache File"))
        {
            GenerateAndUploadWorld(worldDefinition, false);
        }

        if (GUILayout.Button("Delete Local World"))
        {
            DeleteLocalWorld(database);
        }

        GUILayout.Space(10);

        if (GUILayout.Button("Stop Agents"))
        {
            CallReducer("stop_agents");
        }

        if (GUILayout.Button("Start Agents"))
        {
            CallReducer("start_agents");
        }

        GUILayout.Space(10);

        if (GUILayout.Button("Delete All PlayerPrefs"))
        {
            Debug.Log($"Deleted all PlayerPrefs");
            PlayerPrefs.DeleteAll();
        }

        Repaint(); // Request a repaint for the next frame
    }

    private void GenerateAndUploadWorld(WorldDefinition worldDefinition, bool doUpload)
    {
        var host = GetHost();
        var moduleName = GetDatabase();

        bool? connected = null;
        var builder = DbConnection.Builder()
            .WithUri(host)
            .WithDatabaseName(moduleName)
            .OnConnect((_, _, _) => connected = true)
            .OnConnectError(_ => connected = false);
        var conn = builder.Build();
        while (connected == null)
        {
            Thread.Sleep(10);
            conn.FrameTick();
        }

        if (worldDefinition == null)
        {
            Debug.LogError($"Please select WorldDefinition from the SpacetimeDBWindow");
            return;
        }

        Debug.Log($"worldDefinition.name: {worldDefinition.name}"); // prints

        string filename = $"{worldDefinition.name}.cache"; // Spacetime12x12.cache
        string filepath = WorldUploader.ToFilepath(filename); // ~/Assets/{WorldgenFolder}/Spacetime12x12.cache

        // No need to display the dialogue if we are generating the world locally to cache and not uploading it
        if (doUpload)
        {
            // These values are from https://docs.unity3d.com/ScriptReference/EditorUtility.DisplayDialogComplex.html
            // 0 : ok : use cache
            // 1 : cancel : do nothing! do not generate, do not puload
            // 2 : alt : generate again

            bool hasCache = File.Exists(filepath);

            if (hasCache)
            {
                int choice = EditorUtility.DisplayDialogComplex("Use Cached Worldgen?",
                    $"There is a cached world generation file available. Do you want to use it? Choosing No will regenerate the world and update the cached file.\nFilename: {filename}",
                    ok: "Use Cache", cancel: "Cancel", alt: "Generate Again");

                switch (choice)
                {
                    case 0: // ok : use cache
                        Debug.Log($"GenerateAndUploadWorld(): Will not generate new world. Will upload the cached world : {filepath}");
                        WorldUploader.UploadWorldFromRecord(conn, filepath);
                        break;
                    case 2: // : alt : generate again and upload
                        Debug.Log($"GenerateAndUploadWorld(): Will generate, cache, and upload a new world world : {filepath}");
                        WorldUploader.GenerateAndUploadWorld(worldDefinition, conn, filepath);
                        break;
                    default: // User canceled. do nothing
                        Debug.Log($"GenerateAndUploadWorld(): User canceled world upload process");
                        break;
                }
            }
            else
            {
                Debug.Log($"GenerateAndUploadWorld(): Will generate, cache, and upload a new world world : {filepath}");
                WorldUploader.GenerateAndUploadWorld(worldDefinition, conn, filepath);
            }
        }
        else
        {
            Debug.Log($"GenerateAndUploadWorld(): Will generate cache but will not upload : {filepath}");
            WorldUploader.GenerateAndUploadWorld(worldDefinition, conn, filepath);
        }
    }
}