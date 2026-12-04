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
    // https://discussions.unity.com/t/build-pipeline-target-platform-issues/880188/2
    public class AutoBuildTarget
    {
        public BuildTargetGroup BuildTargetGroup;
        public BuildTarget BuildTarget;
        public ScriptingImplementation ScriptBackend;
        public string Name;
        public string Extension;
        public string ExtensionToZip;
        public static string ExecutableName => Environment.GetEnvironmentVariable("EXECUTABLE_NAME");

        // Using getter property because Application.productName and change during the build configuration
        // Path Examples:
        // - C:\TeamCity\work\BitCraftClient_Production_Windows\Build\StandaloneWindows64\BitCraft.exe
        // - C:\TeamCity\work\BitCraftClient_Mac\Build\StandaloneOSX\BitCraft.app\Contents
        // Note for Mac:
        // if we build "BitCraftClient\Build\StandaloneOSX\BitCraft",
        // resulting folder will be BitCraftClient\Build\StandaloneOSX\BitCraft.app
        // we will zip BitCraftClient\Build\StandaloneOSX\BitCraft.app
        public string BuildPath => $"{BuildHooks.ExecutableBuildPath}/{ExecutableName}{Extension}"; // Used for Unity Build Parameter
        public string BuildZipSourceDirectory
        {
            get
            {
                switch (BuildTarget)
                {
                    case BuildTarget.StandaloneOSX:
                        return $"{BuildHooks.ExecutableBuildPath}/{ExecutableName}.app";
                    case BuildTarget.StandaloneWindows:
                    case BuildTarget.StandaloneWindows64:
                        return $"{BuildHooks.ExecutableBuildPath}";
                    case BuildTarget.StandaloneLinux64:
                        return $"{BuildHooks.ExecutableBuildPath}";
                    default:
                        throw new Exception($"AutoBuildTarget.BuildZipSourceDirectory : Unexpected Active Build Target : {EditorUserBuildSettings.activeBuildTarget.ToString()}");
                }
            }
        }

        public bool ZipIncludeBaseDirectory
        {
            get
            {
                switch (BuildTarget)
                {
                    case BuildTarget.StandaloneOSX:
                        return true;
                    default:
                        return false;
                }
            }
        }

        public string BuildZipDestinationFilename
        {
            get
            {
                switch (BuildTarget)
                {
                    case BuildTarget.StandaloneOSX:
                        // return $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft_{BuildTarget}_{TeamCityConfigs.GitBranchName}_{TeamCityConfigs.BuildNumber}.app.tar";
                        return $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft_{BuildTarget}_{TeamCityConfigs.GitBranchName}_{TeamCityConfigs.BuildNumber}.app.zip";
                    case BuildTarget.StandaloneWindows:
                    case BuildTarget.StandaloneWindows64:
                    case BuildTarget.StandaloneLinux64:
                        return $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft_{BuildTarget}_{TeamCityConfigs.GitBranchName}_{TeamCityConfigs.BuildNumber}.zip";
                    default:
                        throw new Exception($"AutoBuildTarget.BuildZipSourceDirectory : Unexpected Active Build Target : {EditorUserBuildSettings.activeBuildTarget.ToString()}");
                }
            }
        }

        public string BuildZipDestinationFilenameTar
        {
            get
            {
                switch (BuildTarget)
                {
                    case BuildTarget.StandaloneOSX:
                        return $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft_{BuildTarget}_{TeamCityConfigs.GitBranchName}_{TeamCityConfigs.BuildNumber}.app.tar";
                    default:
                        throw new Exception($"AutoBuildTarget.BuildZipSourceDirectory : Unexpected Active Build Target : {EditorUserBuildSettings.activeBuildTarget.ToString()}");
                }
            }
        }

        public static AutoBuildTarget Windows64 => new AutoBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64, ScriptingImplementation.IL2CPP, "Windows64", ".exe", ".exe");
        public static AutoBuildTarget Mac => new AutoBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX, ScriptingImplementation.Mono2x, "Mac", "", ".app");
        public static AutoBuildTarget Linux => new AutoBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64, ScriptingImplementation.Mono2x, "Linux", ".x86_64", ".x86_64");

        public AutoBuildTarget(BuildTargetGroup buildTargetGroup, BuildTarget buildTarget, ScriptingImplementation scriptBackend, string name, string extension, string extensionToZip)
        {
            BuildTargetGroup = buildTargetGroup;
            BuildTarget = buildTarget;
            ScriptBackend = scriptBackend;
            Name = name;
            Extension = extension;
            ExtensionToZip = extensionToZip;
        }

        public static AutoBuildTarget GetAutoBuildTargetForCurrentPlatform()
        {
            AutoBuildTarget autoBuildTarget = null;
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.StandaloneWindows64:
                    autoBuildTarget = Windows64;
                    break;

                case BuildTarget.StandaloneOSX:
                    autoBuildTarget = Mac;
                    break;

                default:
                    throw new Exception($"AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform() : Unexpected Active Build Target : {EditorUserBuildSettings.activeBuildTarget.ToString()}");
            }

            Debug.Log($"AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform() : Returning {autoBuildTarget.Name} because EditorUserBuildSettings.activeBuildTarget is {EditorUserBuildSettings.activeBuildTarget.ToString()}");

            return autoBuildTarget;
        }

        public void SetScriptBackend()
        {
            PlayerSettings.SetScriptingBackend(BuildTargetGroup, ScriptBackend);
        }

        public static void SetScriptBackend(AutoBuildTarget autoBuildTarget)
        {
            autoBuildTarget.SetScriptBackend();
        }
    }
}