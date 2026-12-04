using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using BitCraft.WorldGeneration_4_0;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Compilation;
using UnityEngine;

namespace BitCraft
{
    public static class BuildHooks
    {
        private static string Target => EditorUserBuildSettings.activeBuildTarget.ToString();

        private static string AddressableBuildPath
        {
            get
            {
                return $"{Application.dataPath.Replace("Assets", "ServerData")}/{Target}";
            }
        }

        public static string ExecutableBuildPath
        {
            get
            {
                return $"{Application.dataPath.Replace("Assets", "Build")}/{Target}";
            }
        }

        private static string StaticDataPath => $"{Application.dataPath}/_Project/StaticData";

        public static void WebGLPreBuild(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            UnityCloudPreBuild(manifest);

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material != null && material.enableInstancing)
                {
                    // Disable instancing
                    material.enableInstancing = false;
                }
            }

            AssetDatabase.SaveAssets();
        }

        public static void MobilePreBuild(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            UnityCloudPreBuild(manifest);

            if (manifest.TryGetValue("buildNumber", out string buildNumberStr))
            {
                var cloudBuildNumber = Int32.Parse(buildNumberStr);

                var buildTarget = EditorUserBuildSettings.activeBuildTarget;
                var currentBuildNumber = buildTarget == BuildTarget.iOS
                    ? PlayerSettings.iOS.buildNumber
                    : PlayerSettings.Android.bundleVersionCode.ToString();
                var buildNumber = Convert.ToInt32(currentBuildNumber) + cloudBuildNumber;

                if (buildTarget == BuildTarget.iOS)
                {
                    PlayerSettings.iOS.buildNumber = "" + buildNumber + "";
                }
                else if (buildTarget == BuildTarget.Android)
                {
                    PlayerSettings.Android.bundleVersionCode = buildNumber;
                }
                Debug.Log($"Setting build number for target [{buildTarget}]: {buildNumber}");
            }
        }

        public static void SetIcons()
        {
            // Added some lines ...


            var buildTarget = EditorUserBuildSettings.activeBuildTarget;
            var buildTargetGroup = BuildPipeline.GetBuildTargetGroup(buildTarget);
            var namedBuildTarget = NamedBuildTarget.FromBuildTargetGroup(buildTargetGroup);
#if BITCRAFT_PRODUCTION
            var texturePath = "Assets/_Project/StaticAssets/Sprites/App Icons/BitCraft.png";
#else
            var texturePath = "Assets/_Project/StaticAssets/Sprites/App Icons/Internal/1024.png";
#endif
            var iconTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            var icons = new Texture2D[] {
                iconTexture, iconTexture, iconTexture, iconTexture,
                iconTexture, iconTexture, iconTexture, iconTexture
            };
            PlayerSettings.SetIcons(namedBuildTarget, icons, IconKind.Application);
        }

        public static void UnityCloudPreBuild(UnityEngine.CloudBuild.BuildManifestObject manifest)
        {
            Debug.Log("UnityCloud Pre-Build Hook");

            try
            {
                var hash = manifest.GetValue<string>("scmCommitId");
                var buildNumberStr = manifest.GetValue<string>("buildNumber");

                PreBuild(hash, ushort.Parse(buildNumberStr));
            }
            catch (Exception e)
            {
                Debug.LogError("Error in pre-export! Received exception " + e + ", " + e.Message);
            }
        }

        private static bool SkipMetaFiles(string filename)
        {
            return filename.Contains(".meta");
        }

        public static void WebGLPostBuild(string buildFolder)
        {
            // Workaround for Unity Cloud Build inexplicably not supporting WebGL templates
            // (see: https://forum.unity.com/threads/webgl-template.363057/)
            StaticFileDeploy.UploadDirectory(StaticFileDeploy.BucketName, buildFolder, "webgl", new UploadOptions
            {
                ShouldSkip = filename => filename == "TemplateData" || filename == "index.html",
                CustomKey = key =>
                {
                    var r = Regex.Replace(key, @"\w+ WebGL.json", "WebGL.json");
                    return Regex.Replace(r, @"\w+ UnityLoader.js", "UnityLoader.js");
                }
            });

            var templateFolder = $"{Application.dataPath}/_Project/WebGL";
            StaticFileDeploy.UploadDirectory(StaticFileDeploy.BucketName, templateFolder, "webgl", new UploadOptions
            {
                ShouldSkip = SkipMetaFiles
            });

            Debug.Log("WebGL files uploaded successfully");

            PostBuild(buildFolder);
        }

        public static void PostBuild(string buildOutput)
        {
            StaticFileDeploy.UploadDirectory(StaticFileDeploy.BucketName, AddressableBuildPath, $"addressable-content/{Target}");
            Debug.Log("Addressable content files uploaded successfully");
        }

        [MenuItem("BitCraft/TeamCity/PreBuild")]
        public static void TeamCityPreBuild()
        {
            // Print values for debugging
            PrintScriptingDefineSymbols();

            // This is always defined by TeamCity
            // Example : 7e2db901d4b2c3f13c79383960cd1fd83e5fe743
            var commitHashId = TeamCityConfigs.CommitHashId;
            PreBuild(commitHashId, 0);
        }

        // Adds extra symbols to PlayerSettings before compilation, including BITCRAFT_PRODUCTION
        // to select production.json instead of development.json.
        public static void TeamCityDefineExtraSymbols()
        {
            var autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            var extraSymbols = BuildHooks.GetExtraScriptingDefineSymbolsFromEnvironmentVariables();

            AddSymbols(autoBuildTarget.BuildTargetGroup, extraSymbols);

            Debug.Log($"[Build] DefineExtraSymbols() : After Update Symbols : Config.ConfigFile: {Config.ConfigFile}");
        }

        public static void AddSymbols(BuildTargetGroup buildTargetGroup, string[] extraSymbols)
        {
            List<string> defineList = new List<string>(PlayerSettings.GetScriptingDefineSymbolsForGroup(buildTargetGroup).Split(';'));

            bool hasChanges = false;

            Debug.Log($"[Build] DefineExtraSymbols() : Before Update Symbols 1 : Config.ConfigFile: {Config.ConfigFile} , defineList : {JsonConvert.SerializeObject(defineList)}");

            foreach (var extraSymbol in extraSymbols)
            {
                Debug.Log($"[Build] DefineExtraSymbols() : extraSymbol : {extraSymbol} for Group {buildTargetGroup.ToString()}");

                if (!defineList.Contains(extraSymbol))
                {
                    Debug.Log($"[Build] DefineExtraSymbols() : extraSymbol : {extraSymbol} ... Added to defineList for Group {buildTargetGroup.ToString()}");
                    hasChanges = true;

                    defineList.Add(extraSymbol);
                    string defines = string.Join(";", defineList.ToArray());
                    PlayerSettings.SetScriptingDefineSymbolsForGroup(buildTargetGroup, defines);
                }
            }

            Debug.Log($"[Build] DefineExtraSymbols() : Before Update Symbols 2 : Config.ConfigFile: {Config.ConfigFile} , hasChanges : {hasChanges}");

            if (hasChanges)
            {
                Debug.Log($"[Build] DefineExtraSymbols() : hasChanges : true. Triggering AssetDatabase.Refresh()");
                AssetDatabase.Refresh();
            }
        }

        // Note: DefineExtraSymbols() needs to be called as a separate build step before calling this method.
        public static void PreBuild(string scmCommitId, ushort buildNumber)
        {
            Debug.Log($"PreBuild() : 1 : scmCommitId : '{scmCommitId}'");

            if (string.IsNullOrWhiteSpace(scmCommitId))
            {
                throw new ArgumentException($"PreBuild() : scmCommitId is empty.");
            }

            Debug.Log($"PreBuild() : 2 : Calling SetIcons() ...");
            SetIcons();

            var configDirectory = Path.Combine(Application.streamingAssetsPath, "Config");
            var selectedConfigPath = Path.Combine(configDirectory, Config.ConfigFile);
            if (!File.Exists(selectedConfigPath))
            {
                throw new BuildFailedException($"Required config file is missing: {selectedConfigPath}");
            }

            // Keep only the selected self-contained config in builds.
            Debug.Log($"PreBuild() : 3 : Delete other configs ... Config.ConfigFile: {Config.ConfigFile}");
            foreach (var configFile in Directory.GetFiles(configDirectory, "*.json", SearchOption.TopDirectoryOnly))
            {
                if (Path.GetFileName(configFile) != Config.ConfigFile)
                {
                    Debug.Log($"PreBuild() : 3 : Delete other configs ... Config.ConfigFile: {Config.ConfigFile} -> Delete {configFile}");
                    File.Delete(configFile);
                }
            }

#if UNITY_STANDALONE_OSX
            Debug.Log($"PreBuild() : 4 : OSX : Set PlayerSettings.SetIl2CppCodeGeneration ...");
            //Mac builds are too big for linker to process. This setting will reduce build size
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Standalone, Il2CppCodeGeneration.OptimizeSize);
#endif

            Debug.Log($"PreBuild() : 5 : AssetDatabase.LoadAssetAtPath ...");
            var buildVersion = AssetDatabase.LoadAssetAtPath<BuildVersion>("Assets/BuildVersion.asset");
            if (buildVersion == null)
            {
                throw new Exception("Failed to load BuildVersion asset. Build won't have git commit hash");
            }

            buildVersion.GitHash = scmCommitId.Substring(0, 8);
            buildVersion.BuildNumber = buildNumber;
            EditorUtility.SetDirty(buildVersion);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("PreBuild() : Re-Importing VFX Graphs");
            var guids = AssetDatabase.FindAssets("t:VisualEffectAsset");
            for (int i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }
            Debug.Log("PreBuild() : Done Re-Importing VFX Graphs");

            var option = GetOptionalEnvironmentVariable("UNITY_BUILD_ADDRESSABLES_WITH_PLAYER_BUILD");
            var settings = AddressableBuild.GetDefaultSettings();

            if (!string.IsNullOrWhiteSpace(option))
            {
                if (option == "BuildWithPlayer")
                {
                    Debug.Log($"AddressableBuild.getSettingsObject() : Settings.BuildAddressablesWithPlayerBuild : {settings.BuildAddressablesWithPlayerBuild.ToString()} -> {option}");
                    settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                }
                else if (option == "DoNotBuildWithPlayer")
                {
                    Debug.Log($"AddressableBuild.getSettingsObject() : Settings.BuildAddressablesWithPlayerBuild : {settings.BuildAddressablesWithPlayerBuild.ToString()} -> {option}");
                    settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;
                }

                EditorUtility.SetDirty(settings);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log($"PreBuild() : NO LONGER calling FMODUnity.EditorUtils.CallStartupMethodsWhenReady() to fix FMOD for Mac. If it's broken for Mac, then uncomment the below line.");

            // This was commented out following an FMOD update.
            //FMODUnity.EditorUtils.CallStartupMethodsWhenReady(doNotPrompt: true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"PreBuild() : Completed.");
        }

        public static void TeamCityBuild()
        {
            Debug.Log($"TeamCityBuild()");

            try
            {
                // Print values for debugging
                PrintScriptingDefineSymbols();

                TeamCityPreBuild();

                var option = Environment.GetEnvironmentVariable("UNITY_BUILD_ADDRESSABLES_WITH_PLAYER_BUILD");
                Debug.Log($"[Build] TeamCityBuild() : UNITY_BUILD_ADDRESSABLES_WITH_PLAYER_BUILD : '{option}'");

                if (option == "BuildContentsOnly")
                {
                    // Build Addressables
                    var isSuccessAddressable = AddressableBuild.BuildAddressablesWithDefaultProfile();

                    if (!isSuccessAddressable)
                    {
                        throw new Exception("TeamCityBuild() : AddressableBuild.BuildAddressablesWithDefaultProfile() : Failed to build addressables.");
                    }

                    Debug.Log($"[Build] TeamCityBuild() : Calling TeamCityPostBuild");
                    TeamCityPostBuild();

                    EditorApplication.Exit(0);
                }
                else
                {
                    var (options, summary) = TeamCityBuildCore();

                    Debug.Log($"[Build] TeamCityBuild() : summary : {summary.result.ToString()}");

                    if (summary.result == BuildResult.Succeeded)
                    {
                        Debug.Log("[Build] Build succeeded: " + summary.totalSize + " bytes");
                        Debug.Log($"[Build] TeamCityBuild() : Calling TeamCityPostBuild");
                        TeamCityPostBuild();
                        Debug.Log($"[Build] TeamCityBuild() : Calling SendDiscordNotification(true)");
                    }
                    else
                    {
                        Debug.Log($"[Build] TeamCityBuild() : Build Failed. Calling SendDiscordNotification(false). Reason: {summary.ToString()}");
                        SendDiscordNotification(false, summary.ToString());
                    }

                    // Utility function when calling this from the editor
                    if (!Application.isBatchMode)
                    {
                        if (summary.result == BuildResult.Succeeded)
                        {
                            if (Application.platform == RuntimePlatform.WindowsEditor)
                            {
                                var outputPath = $"{Directory.GetCurrentDirectory()}/{options.locationPathName}";
                                outputPath = outputPath.Replace("/", "\\");

                                // Open the build folder if on Windows.
                                System.Diagnostics.Process.Start("explorer.exe", $"/select,{outputPath}");
                            }
                        }
                    }

                    var returnCode = summary.result == BuildResult.Succeeded ? 0 : 1;
                    Debug.Log($"TeamCityBuild() : Returning ReturnCode {returnCode}");

                    EditorApplication.Exit(returnCode);
                }
            }
            catch (Exception ex)
            {
                Debug.Log($"TeamCityBuild() : Received an exception : {ex.ToString()}");
                SendDiscordNotification(false, ex.ToString());

                throw ex;
            }
        }

        private static (BuildPlayerOptions, BuildSummary) TeamCityBuildCore()
        {
            // Build
            string[] ScenesToInclude =
            {
                "Assets/_Project/Scenes/Main.unity"
            };

            // Apply target dependent client build configuration.
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            PlayerSettings.SetScriptingBackend(autoBuildTarget.BuildTargetGroup, autoBuildTarget.ScriptBackend);
            var finalPath = autoBuildTarget.BuildPath;

            var buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = ScenesToInclude,
                locationPathName = finalPath,
                target = autoBuildTarget.BuildTarget,
                targetGroup = autoBuildTarget.BuildTargetGroup,
                extraScriptingDefines = GetExtraScriptingDefineSymbolsFromEnvironmentVariables(),
                options = BuildOptions.Development,
            };

            Debug.Log($"BuildPipeline.BuildPlayer() : BuildPlayerOptions with Options : {JsonConvert.SerializeObject(buildPlayerOptions)}");

            // Build the client and assets.
            var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            var summary = report.summary;

            Debug.Log($"BuildPipeline.BuildPlayer() : BuildPipeline.BuildPlayer 1: summary.totalErrors : {summary.totalErrors}");
            Debug.Log($"BuildPipeline.BuildPlayer() : BuildPipeline.BuildPlayer 2: summary : \n{JsonConvert.SerializeObject(summary)}");

            var errors = new List<string>();

            foreach (var buildStep in report.steps)
            {
                errors.Clear();

                foreach (var message in buildStep.messages)
                {
                    switch (message.type)
                    {
                        case LogType.Error:
                        case LogType.Assert:
                        case LogType.Exception:
                            var msg = $"BuildPipeline.BuildPlayer() : buildStep.name : {buildStep.name} , buildStep.depth : {buildStep.depth} , report.steps.Length : {report.steps.Length} -> message : [{message.type.ToString()}] : {message.content}";

                            errors.Add(msg);

                            TeamCityMessageInfo(msg);
                            break;
                    }
                }
            }

            if (summary.result != BuildResult.Succeeded)
            {
                foreach (var error in errors)
                {
                    TeamCityMessageError(error);
                }
            }

            return (buildPlayerOptions, summary);
        }

        private static string[] GetExtraScriptingDefineSymbolsFromEnvironmentVariables()
        {
            // Expected Values
            // - Empty : ""
            // - Single : "BITCRAFT_QA"
            // - Multiple : "BITCRAFT_QA,UNITY_DEBUG"
            var defines = GetOptionalEnvironmentVariable("UNITY_EXTRA_SCRIPTING_DEFINES");

            if (string.IsNullOrWhiteSpace(defines))
            {
                return new string[] { };
            }
            else
            {
                return defines.Split(',').Select(x => x.Trim()).ToArray();
            }
        }

        // Optional - values can be null or empty.
        public static string GetOptionalEnvironmentVariable(string key)
        {
            var value = Environment.GetEnvironmentVariable(key);

            return value;
        }

        public static void TeamCityPostBuild()
        {
            var option = Environment.GetEnvironmentVariable("UNITY_BUILD_ADDRESSABLES_WITH_PLAYER_BUILD");
            Debug.Log($"[Build] TeamCityPostBuild() : UNITY_BUILD_ADDRESSABLES_WITH_PLAYER_BUILD : '{option}'");

            if (option == "BuildWithPlayer")
            {
                var bucketName = S3Config.CreateForAddressableUploads().BucketName;
                Debug.Log($"TeamCityPostBuild() : Calling StaticFileDeploy.UploadDirectory() : BucketName : {bucketName} ...");
                StaticFileDeploy.UploadDirectory(bucketName, AddressableBuildPath, $"addressable-content/{Target}");
                Debug.Log($"TeamCityPostBuild() : Calling StaticFileDeploy.UploadDirectory() : BucketName : {bucketName} ... Addressable content files uploaded successfully");
            }

            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            Debug.Log($"[Build] TeamCityPostBuild() : Performing Platform Dependent Operations for the target platform : {autoBuildTarget.Name}");

            if (autoBuildTarget.BuildTarget == BuildTarget.StandaloneOSX)
            {
                Debug.Log("[Build] TeamCityPostBuild() : Calling MakeMacBuildExecutable() ...");
                MakeMacBuildExecutable();

                string sourceAppFile = autoBuildTarget.BuildZipSourceDirectory;
                string destinationTarFile = autoBuildTarget.BuildZipDestinationFilename;

#if UNITY_STANDALONE_OSX
                // https://issuetracker.unity3d.com/issues/macos-build-is-damaged-and-cannot-be-opened-error-when-downloading-unity-build-from-internet
                Debug.Log("[Build] TeamCityPostBuild() : #if UNITY_STANDALONE_OSX : Calling CodeSignAppBundle()");
                UnityEditor.OSXStandalone.MacOSCodeSigning.CodeSignAppBundle($"{sourceAppFile}/Contents/PlugIns/fmodstudioL.bundle");
                UnityEditor.OSXStandalone.MacOSCodeSigning.CodeSignAppBundle($"{sourceAppFile}/Contents/PlugIns/resonanceaudio.bundle");
                UnityEditor.OSXStandalone.MacOSCodeSigning.CodeSignAppBundle($"{sourceAppFile}");
#endif

                Debug.Log($"[Build] TeamCityPostBuild() : [Skipped] Calling PerformZipFileWithWsl() ... {sourceAppFile} -> {destinationTarFile}");
                // PerformZipFileAsTar(sourceAppFile, autoBuildTarget.BuildZipDestinationFilenameTar);
                PerformZipFileWithWsl(sourceAppFile, destinationTarFile);
            }
            else
            {
                Debug.Log("[Build] TeamCityPostBuild() : Calling PerformZipFile() ...");
                PerformZipFile();
            }

            Debug.Log("[Build] TeamCityPostBuild() : Calling PerformExecutableZipFileUpload() ...");
            PerformExecutableZipFileUpload();

            Debug.Log($"[Build] TeamCityBuild() : Calling SendDiscordNotification(true)");
            SendDiscordNotification(true);
        }

        private static void MakeMacBuildExecutable()
        {
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();

            if (autoBuildTarget.BuildTarget != BuildTarget.StandaloneOSX)
            {
                Debug.Log("GrantAccess() : Platform is not OSX. Skipping...");
                return;
            }

            // https://stackoverflow.com/questions/57041564/how-to-run-properly-chmod-in-osx-with-c
            // Game.app/Contents/MacOS/Game
            // Contents/MacOS/Game\
            string sourceDirectoryPath = autoBuildTarget.BuildZipSourceDirectory;

            MakeFileExecutable(sourceDirectoryPath);
        }

        // https://stackoverflow.com/questions/9108399/how-to-grant-full-permission-to-a-file-created-by-my-application-for-all-users
        // https://stackoverflow.com/questions/6095389/how-to-give-permissions-for-folders-in-c
        private static void GrantAccessFolder(string fullPath)
        {
            DirectoryInfo dInfo = new DirectoryInfo(fullPath);
            DirectorySecurity dSecurity = dInfo.GetAccessControl();
            dSecurity.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.FullControl, InheritanceFlags.ObjectInherit | InheritanceFlags.ContainerInherit, PropagationFlags.NoPropagateInherit, AccessControlType.Allow));
            dInfo.SetAccessControl(dSecurity);
        }

        // https://stackoverflow.com/questions/7590446/set-file-permissions-in-c-sharp
        // private static void GrantAccessFile2(string fileName)
        // {
        //     // Get a FileSecurity object that represents the
        //     // current security settingsEditor
        //     FileSecurity fSecurity = File.GetAccessControl(fileName);

        //     // Add the FileSystemAccessRule to the security settings.
        //     fSecurity.AddAccessRule(new FileSystemAccessRule(account, rights, controlType));

        //     // Set the new access settings.
        //     File.SetAccessControl(fileName, fSecurity);
        // }

        // https://stackoverflow.com/questions/1469764/run-command-prompt-commands
        public static void MakeFileExecutable(string filePath)
        {
            Debug.Log($"[Build] GrantAccessFile() : filePath : {filePath}");

            System.Diagnostics.Process process = new System.Diagnostics.Process();
            System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
            startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            startInfo.FileName = "cmd.exe";
            startInfo.Arguments = $"/C chmod -R 777 {filePath}";

            // https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.redirectstandardoutput?view=net-9.0&redirectedfrom=MSDN#System_Diagnostics_ProcessStartInfo_RedirectStandardOutput
            // UseShellExecute must be false when RedirectStandardOutput or RedirectStandardError is true
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            process.StartInfo = startInfo;
            process.Start();

            Debug.Log($"[Build] GrantAccessFile() : cmd output : {process.StandardOutput.ReadToEnd()}");
            Debug.Log($"[Build] GrantAccessFile() : cmd Error : {process.StandardError.ReadToEnd()}");

            process.WaitForExit();

            // D:\Development\cl\BitCraftClient\Build\Builds_Mac.app\Contents\MacOS
            // D:/Development/cl/BitCraftClient/Build/StandaloneOSX/BitCraft.app/Contents/MacOS/BitCraft

            Debug.Log($"[Build] GrantAccessFile() : cmd finished with exit code {process.ExitCode}");
        }

        public static void PerformZipFileAsTar(string sourceAppFile, string destinationTarFile)
        {
            Debug.Log($"[Build] PerformZipFileAsTar() : filePath : {sourceAppFile} -> {destinationTarFile}");

            System.Diagnostics.Process process = new System.Diagnostics.Process();
            System.Diagnostics.ProcessStartInfo startInfo = new System.Diagnostics.ProcessStartInfo();
            startInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            // startInfo.FileName = "cmd.exe";
            // startInfo.Arguments = $"/C 7z a {appName}.app.tar {appName}.app";

            // Win32Exception: ApplicationName='7z.exe', CommandLine='a BitCraft.app.tar BitCraft.app', CurrentDirectory='', Native error= The system cannot find the file specified.
            // startInfo.FileName = "7z.exe";
            // startInfo.Arguments = $"a {appName}.app.tar {appName}.app";

            // [Build] PerformZipFileAsTar() : cmd Error :
            // WARNING: The system cannot find the file specified.
            // BitCraft.app
            startInfo.FileName = @"C:\Program Files\7-Zip\7z.exe";
            startInfo.Arguments = $"a {destinationTarFile} {sourceAppFile}";

            // https://learn.microsoft.com/en-us/dotnet/api/system.diagnostics.processstartinfo.redirectstandardoutput?view=net-9.0&redirectedfrom=MSDN#System_Diagnostics_ProcessStartInfo_RedirectStandardOutput
            // UseShellExecute must be false when RedirectStandardOutput or RedirectStandardError is true
            startInfo.UseShellExecute = false;
            startInfo.RedirectStandardOutput = true;
            startInfo.RedirectStandardError = true;

            process.StartInfo = startInfo;
            process.Start();

            Debug.Log($"[Build] PerformZipFileAsTar() : cmd output : {process.StandardOutput.ReadToEnd()}");
            Debug.Log($"[Build] PerformZipFileAsTar() : cmd Error : {process.StandardError.ReadToEnd()}");

            process.WaitForExit();

            // D:\Development\cl\BitCraftClient\Build\Builds_Mac.app\Contents\MacOS
            // D:/Development/cl/BitCraftClient/Build/StandaloneOSX/BitCraft.app/Contents/MacOS/BitCraft

            Debug.Log($"[Build] PerformZipFileAsTar() : cmd finished with exit code {process.ExitCode}");
        }

        // https://discussions.unity.com/t/mac-build-breaking-when-uploaded-to-storage/836918/17
        // Equivalent to: `wsl zip -rq game.zip ./build/*`
        public static void PerformZipFileWithWsl(string sourceAppFile, string destinationZipFile)
        {
            // We need to convert the paths to access the windows files from ubuntu
            // C:/TeamCity/work/BitCraftClient_Mac/Build/StandaloneOSX/BitCraft.app -> C:/TeamCity/work/BitCraftClient_Mac/Build/BitCraft_StandaloneOSX_32.app.tar
            // /mnt/c/TeamCity/work/BitCraftClient_Mac/Build/StandaloneOSX/BitCraft.app
            string ToLinuxPath(string windowsPath)
            {
                var path = "/mnt/" + FirstCharToUpper(windowsPath).Replace("\\", "/").Replace(":/", "/");
                return path;
            }

            string FirstCharToUpper(string input)
            {
                return input switch
                {
                    null => throw new ArgumentNullException(nameof(input)),
                    "" => throw new ArgumentException($"{nameof(input)} cannot be empty", nameof(input)),
                    _ => input[0].ToString().ToLower() + input.Substring(1)
                };
            }

            // Modify paths to prettify the zip structure
            var sourceAppFileFolder = ToLinuxPath(Path.GetDirectoryName(sourceAppFile));
            sourceAppFile = Path.GetFileName(sourceAppFile);
            destinationZipFile = Path.GetFileName(destinationZipFile);

            using var wslZip = new System.Diagnostics.Process();

            // Example: "wsl.exe cd /mnt/c/TeamCity/work/BitCraftClient_Mac/Build/StandaloneOSX; zip -rq ../BitCraft_StandaloneOSX_35.app.zip BitCraft.app"
            wslZip.StartInfo.FileName = "wsl.exe";
            wslZip.StartInfo.Arguments = $"cd {sourceAppFileFolder}; zip -rq ../{destinationZipFile} {sourceAppFile}";
            // Note: We could do the following too:
            // wslZip.StartInfo.Arguments = $"cd {sourceAppFileFolder}; chmod -R 777 {sourceAppFile}; zip -rq ../{destinationZipFile} {sourceAppFile}";
            wslZip.StartInfo.UseShellExecute = false;
            wslZip.StartInfo.CreateNoWindow = true;
            wslZip.StartInfo.RedirectStandardError = true;
            wslZip.StartInfo.RedirectStandardOutput = true;
            wslZip.StartInfo.StandardOutputEncoding = Encoding.Unicode;
            wslZip.StartInfo.StandardErrorEncoding = Encoding.Unicode;

            wslZip.Start();
            Debug.Log($"[Build] PerformZipFileWithWsl() : Calling as Linux Path `{wslZip.StartInfo.Arguments}`");

            Debug.Log($"[Build] PerformZipFileWithWsl() : cmd output : {wslZip.StandardOutput.ReadToEnd()}");
            Debug.Log($"[Build] PerformZipFileWithWsl() : cmd Error : {wslZip.StandardError.ReadToEnd()}");

            wslZip.WaitForExit();

            Debug.Log($"[Build] PerformZipFileWithWsl() : cmd finished with exit code {wslZip.ExitCode}");
        }

        private static void PrintOutput(object sender, System.Diagnostics.DataReceivedEventArgs e)
        {
            Debug.Log($"[Build] PrintOutput() : {e.Data}");
        }

        public static void PerformNoOps()
        {
            Debug.Log($"PerformNoOps()");
        }

        public static void ThrowExceptions()
        {
            Debug.Log($"BuildHooks.ThrowExceptions()");

            throw new Exception("This is an expected exception to test TeamCity workflow");
        }

        public static void ExitCodeTestCorrect()
        {
            Debug.Log($"BuildHooks.ExitCodeTestCorrect() : Returning exit code 1. This should fail TeamCity jobs.");

            EditorApplication.Exit(1);
        }

        public static int ExitCodeTestWrong()
        {
            Debug.Log($"BuildHooks.ExitCodeTestWrong() : Returning exit code 1. This should fail TeamCity jobs.");

            return 1;
        }

        // Known Exceptions:
        // - DirectoryNotFoundException: Could not find a part of the path "D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip".
        // - IOException: Could not create file "D:\Development\cl\BitCraftClient\Build\BitCraft_Windows_60.zip". File already exists.
        // - IOException: Sharing violation on path D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip
        [MenuItem("BitCraft/Build Addressable/ZipFile")]
        public static void PerformZipFile()
        {
            // Windows :
            // Mac Current : C:\TeamCity\work\BitCraftClient_Mac\Build\StandaloneOSX\BitCraft
            // Mac : C:\TeamCity\work\BitCraftClient_Mac\Build\StandaloneOSX
            // Mac : C:\TeamCity\work\BitCraftClient_Mac\Build\StandaloneOSX\BitCraft.app
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            string sourceDirectoryPath = autoBuildTarget.BuildZipSourceDirectory;
            string zipPath = autoBuildTarget.BuildZipDestinationFilename;

            var builder = new StringBuilder();

            builder.AppendLine($"BuildHooks.ZipFile() : Starting to zip using the following options. This may take a while...");
            builder.AppendLine($"- ExecutableBuildPath : {ExecutableBuildPath}");
            builder.AppendLine($"- AddressableBuildPath : {AddressableBuildPath}");
            builder.AppendLine($"- sourceDirectoryPath : {sourceDirectoryPath}");
            builder.AppendLine($"- zipPath : {zipPath}");

            Debug.Log(builder.ToString());

            File.Delete(zipPath); // This is safe even if file does not exist at the path.
            ZipFile.CreateFromDirectory(sourceDirectoryPath, zipPath, System.IO.Compression.CompressionLevel.Optimal, autoBuildTarget.ZipIncludeBaseDirectory); // This will throw if File already exists at the path.
        }

        // Known Exceptions:
        // - DirectoryNotFoundException: Could not find a part of the path "D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip".
        // - IOException: Could not create file "D:\Development\cl\BitCraftClient\Build\BitCraft_Windows_60.zip". File already exists.
        // - IOException: Sharing violation on path D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip
        // - ArgumentException: UploadFile() : No such file: '/Users/mpc/Development/cl/BitCraftClient/Build/BitCraft-QA.exe.zip'
        [MenuItem("BitCraft/Build Addressable/ZipFile Executable Upload")]
        public static void PerformExecutableZipFileUpload()
        {
            S3Config s3Config = S3Config.CreateForExecutableUploads();
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            string zipPath = autoBuildTarget.BuildZipDestinationFilename;

            // For testing to upload a small file
            if (!Application.isBatchMode)
            {
                zipPath = $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft-QA.exe.zip";
            }

            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : Trying to zip using the following paths:");
            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : - bucketName : {s3Config.BucketName}");
            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : - zipPath : {zipPath}");

            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : Starting to upload the file {zipPath} ... (This may take a while for large files)");
            string uploadUrl = StaticFileDeploy.UploadFile(s3Config, zipPath);
            Environment.SetEnvironmentVariable("UNITY_EXECUTABLE_UPLOAD_URL", uploadUrl, EnvironmentVariableTarget.Process);

            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : Starting to upload the file {zipPath} ... (This may take a while for large files) ... Completed.");

            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : Setting TeamCity Build Status Message to the download URL : {uploadUrl} ...");
            TeamCityMessageBuildStatus(uploadUrl);
            Debug.Log($"BuildHooks.PerformExecutableZipFileUpload() : Setting TeamCity Build Status Message to the download URL : {uploadUrl} ... Done.");
        }

        // Used by TeamCity CI/CD, do not rename this function.
        [MenuItem("BitCraft/TeamCity/Print Scripting Define Symbols")]
        public static void PrintScriptingDefineSymbols()
        {
            var symbols = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.FromBuildTargetGroup(EditorUserBuildSettings.selectedBuildTargetGroup));
            Debug.Log($"BuildHooks.PrintScriptingDefineSymbols() : script define symbols for {EditorUserBuildSettings.selectedBuildTargetGroup.ToString()} : {symbols}");
        }

        // =======================================================
        // Discord Notifications
        // =======================================================
        public static void TeamCitySendDiscordNotificationSuccess()
        {
            SendDiscordNotification(true);
        }

        public static void TeamCitySendDiscordNotificationFailure()
        {
            SendDiscordNotification(false, "Test Error");
        }

        private static void SendDiscordNotification(bool isSuccess, string exceptionMessage = "")
        {
            Debug.Log($"BuildHooks.SendDiscordNotification()");

            // Consts
            var teamCityIconUrl = "https://upload.wikimedia.org/wikipedia/commons/thumb/8/8e/TeamCity_Icon.png/480px-TeamCity_Icon.png";
            var failColor = 13631488; // #d00000
            var warning = 15258703; // #e8d44f
            var successColor = 3581518; // #36a64e

            // Vars
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            var webHookUrl = Environment.GetEnvironmentVariable("WEBHOOK_URL");
            var commitId = Environment.GetEnvironmentVariable("BUILD_VCS_NUMBER"); // 802dea9e4adaeb471b1e347d8dd69b8166e4c10b
            var commitUrl = $"https://github.com/clockworklabs/BitCraftClient/commit/{commitId}";
            var branchName = Environment.GetEnvironmentVariable("GIT_BRANCH");
            var platformName = autoBuildTarget.Name; // Windows, Mac, ..
            var buildTitle = $"{platformName} #{Environment.GetEnvironmentVariable("BUILD_NUMBER")}"; // 91
            var buildUrl = Environment.GetEnvironmentVariable("BUILD_URL"); // "https://teamcity.testing.bitcraftonline.com/build/301";
            var buildResult = isSuccess ? "Build Success" : "Build Failure";
            var downloadLink = Environment.GetEnvironmentVariable("UNITY_EXECUTABLE_UPLOAD_URL"); // "https://bitcraft-builds-testing-executables.nyc3.digitaloceanspaces.com/BitCraft_StandaloneWindows64_96.zip";

            var body = new DiscordWebhookBody()
            {
                username = "TeamCity Bot",
                avatar_url = teamCityIconUrl,
                embeds = new List<Embed>()
                {
                    new Embed()
                    {
                        author = new Author()
                        {
                            name = "TeamCity Bot",
                            url = buildUrl,
                            icon_url = teamCityIconUrl,
                        },
                        title = buildTitle,
                        url = buildUrl,
                        color = isSuccess ? successColor : failColor,
                        fields = new List<Field>()
                        {
                            new Field()
                            {
                                name = buildResult,
                                value = $"[{buildTitle}]({buildUrl})",
                                inline = true,
                            },
                            new Field()
                            {
                                name = "Branch",
                                value = branchName,
                                inline = true,
                            },
                            new Field()
                            {
                                name = "Platform",
                                value = platformName,
                                inline = true,
                            },
                            new Field()
                            {
                                name = "Commit",
                                value = $"[{commitId}]({commitUrl})",
                                inline = true,
                            },
                            isSuccess ? new Field()
                            {
                                name = "Download",
                                value = $"[Download Link]({downloadLink})",
                                inline = true,
                            } : new Field()
                            {
                                name = "Error",
                                value = exceptionMessage,
                                inline = true,
                            },
                            // TODO: Would be nice to have these items:
                            // new Field()
                            // {
                            //     name = "Started By",
                            //     value = $"[GitHub PR]({prLink})",
                            //     inline = true,
                            // },
                            // new Field()
                            // {
                            //     name = "Build Duration",
                            //     value = $"[GitHub PR]({prLink})",
                            //     inline = true,
                            // },
                        }
                    }
                }
            };

            var json = JsonConvert.SerializeObject(body);

            Debug.Log($"BuildHooks.SendDiscordNotification() : Sending Request ...");

            var response = HttpRequestUtil.PostRequest(webHookUrl, json);

            Debug.Log($"BuildHooks.SendDiscordNotification() : Sending Request ... Completed. response : {response}");
        }

        // =======================================================
        // Digital Ocean Policies
        // =======================================================
        public static void PutLifecycleConfigurationsForDigitalOceanS3Bucket()
        {
            Debug.Log($"BuildHooks.PutLifecycleConfigurationsForDigitalOceanS3Bucket()");

            var expirationDays = int.Parse(TeamCityConfigs.GetFromEnvironmentVariableOrThrow("S3_POLICY_EXPIRATION_DAYS"));

            S3Config s3Config1 = S3Config.CreateForAddressableUploads();
            S3Config s3Config2 = S3Config.CreateForExecutableUploads();

            Debug.Log($"BuildHooks.PutLifecycleConfigurationsForDigitalOceanS3Bucket() : Calling SetLifecyclePolicy for CreateForAddressableUploads()");
            StaticFileDeploy.PutLifecycleConfiguration(s3Config1, expirationDays);

            Debug.Log($"BuildHooks.PutLifecycleConfigurationsForDigitalOceanS3Bucket() : Calling SetLifecyclePolicy for CreateForExecutableUploads()");
            StaticFileDeploy.PutLifecycleConfiguration(s3Config2, expirationDays);
        }

        // =======================================================
        // TeamCity Helpers
        // =======================================================
        public static void TeamCityMessageInfo(string message)
        {
            // parsing TeamCity service message:
            // escaped_value uses substitutions: '->|', [->|[, ]->|], |->||, newline->|n
            message = message
                .Replace("|", "||")
                .Replace("'", "|'")
                .Replace("[", "|[")
                .Replace("]", "|]")
                .Replace("\n", "|n");

            UnityEngine.Debug.Log($"BuildHooks.TeamCityMessageInfo() : message : {message}");
            UnityEngine.Debug.Log($"##teamcity[message text='{message}']");
        }

        public static void TeamCityMessageError(string message)
        {
            // parsing TeamCity service message:
            // escaped_value uses substitutions: '->|', [->|[, ]->|], |->||, newline->|n
            message = message
                .Replace("|", "||")
                .Replace("'", "|'")
                .Replace("[", "|[")
                .Replace("]", "|]")
                .Replace("\n", "|n");

            UnityEngine.Debug.Log($"BuildHooks.TeamCityMessageError() : message : {message}");
            UnityEngine.Debug.Log($"##teamcity[buildProblem description='{message}']");
        }

        public static void TeamCityMessageBuildStatus(string message)
        {
            // parsing TeamCity service message:
            // escaped_value uses substitutions: '->|', [->|[, ]->|], |->||, newline->|n
            message = message
                .Replace("|", "||")
                .Replace("'", "|'")
                .Replace("[", "|[")
                .Replace("]", "|]")
                .Replace("\n", "|n");

            UnityEngine.Debug.Log($"BuildHooks.TeamCityMessageBuildStatus() : message : {message}");
            UnityEngine.Debug.Log($"##teamcity[buildStatus text='{message}']");
        }
    }
}