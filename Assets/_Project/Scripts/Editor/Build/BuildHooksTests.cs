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
    public static class BuildHooksTests
    {
        [MenuItem("BitCraft/TeamCity/Tests/Define Symbol Test 2")]
        public static void DefineExtraSymbolsTest()
        {
            var autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            var extraSymbols = new string[] { "SOME_TESTS" };

#if SOME_TESTS
            Debug.Log($"[Build] DefineExtraSymbolsTest() : #if SOME_TESTS 1");
#endif

            Debug.Log($"[Build] DefineExtraSymbolsTest() : Adding Symbol SOME_TESTS");

            BuildHooks.AddSymbols(autoBuildTarget.BuildTargetGroup, extraSymbols);

#if SOME_TESTS
            Debug.Log($"[Build] DefineExtraSymbolsTest() : #if SOME_TESTS 2");
#endif

            CompilationPipeline.RequestScriptCompilation();

#if SOME_TESTS
            Debug.Log($"[Build] DefineExtraSymbolsTest() : #if SOME_TESTS 3");
#endif

            Debug.Log($"[Build] DefineExtraSymbolsTest() : AFter Update Symbols : Config.ConfigFile: {Config.ConfigFile}");
        }

        [MenuItem("BitCraft/TeamCity/Tests/Perform Zip File As Tar")]
        public static void PerformZipFileAsTarTest()
        {
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.Mac;
            string sourceDirectoryPath = $"{autoBuildTarget.BuildZipSourceDirectory}";

            string source = autoBuildTarget.BuildZipSourceDirectory;
            string destination = autoBuildTarget.BuildZipDestinationFilename;
            BuildHooks.PerformZipFileAsTar(source, destination);
        }

        [MenuItem("BitCraft/TeamCity/Tests/Perform Zip File With WSL")]
        public static void PerformZipFileWithWslTest()
        {
            string source = "C:/TeamCity/work/BitCraftClient_Mac/Build/StandaloneOSX/BitCraft.app";
            string destination = "C:/TeamCity/work/BitCraftClient_Mac/Build/StandaloneOSX/BitCraft_wsl.app.zip";
            BuildHooks.PerformZipFileWithWsl(source, destination);
        }

        // Known Exceptions:
        // - DirectoryNotFoundException: Could not find a part of the path "D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip".
        // - IOException: Could not create file "D:\Development\cl\BitCraftClient\Build\BitCraft_Windows_60.zip". File already exists.
        // - IOException: Sharing violation on path D:\Development\cl\BitCraftClient\Build\StandaloneWindows64\BitCraft_Windows_60.zip
        // - ArgumentException: UploadFile() : No such file: '/Users/mpc/Development/cl/BitCraftClient/Build/BitCraft-QA.exe.zip'
        [MenuItem("BitCraft/TeamCity/Tests/ZipFile Executable Upload")]
        public static void PerformExecutableZipFileUploadTestsTests()
        {
            S3Config s3Config = S3Config.CreateForExecutableUploads();
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.GetAutoBuildTargetForCurrentPlatform();
            string zipPath = $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft-QA.exe.zip";

            Debug.Log($"BuildHooksTests.PerformExecutableZipFileUploadTests() : Trying to zip using the following paths:");
            Debug.Log($"BuildHooksTests.PerformExecutableZipFileUploadTests() : - bucketName : {s3Config.BucketName}");
            Debug.Log($"BuildHooksTests.PerformExecutableZipFileUploadTests() : - zipPath : {zipPath}");

            Debug.Log($"BuildHooksTests.PerformExecutableZipFileUploadTests() : Starting to upload the file {zipPath} ... (This may take a while for large files)");
            string uploadUrl = StaticFileDeploy.UploadFile(s3Config, zipPath);
            Environment.SetEnvironmentVariable("UNITY_EXECUTABLE_UPLOAD_URL", uploadUrl, EnvironmentVariableTarget.Process);

            Debug.Log($"BuildHooksTests.PerformExecutableZipFileUploadTests() : Starting to upload the file {zipPath} ... (This may take a while for large files) ... Completed.");

        }

        [MenuItem("BitCraft/TeamCity/Tests/Grant Access Mac")]
        public static void GrantAccessFileTest()
        {
            AutoBuildTarget autoBuildTarget = AutoBuildTarget.Mac;

            // https://stackoverflow.com/questions/57041564/how-to-run-properly-chmod-in-osx-with-c
            // string sourceDirectoryPath = autoBuildTarget.BuildZipSourceDirectory + $"/Contents/MacOS/BitCraft";
            // Game.app/Contents/MacOS/Game
            // Contents/MacOS/Game\
            // string sourceDirectoryPath = $"{autoBuildTarget.BuildZipSourceDirectory}/Contents/MacOS/{Application.productName}";
            string sourceDirectoryPath = $"{autoBuildTarget.BuildZipSourceDirectory}";

            BuildHooks.MakeFileExecutable(sourceDirectoryPath);


            // string filepath = $"{Application.dataPath.Replace("Assets", "Build")}/BitCraft-QA.exe.zip";
        }

        [MenuItem("BitCraft/TeamCity/Tests/Inspect AutoBuildTargets")]
        public static void InspectAutoBuildTargets()
        {
            Debug.Log($"BuildHooksTests.InspectAutoBuildTargets() : Windows : {JsonConvert.SerializeObject(AutoBuildTarget.Windows64)}");
            Debug.Log($"BuildHooksTests.InspectAutoBuildTargets() : Mac : {JsonConvert.SerializeObject(AutoBuildTarget.Mac)}");
            Debug.Log($"BuildHooksTests.InspectAutoBuildTargets() : Linux : {JsonConvert.SerializeObject(AutoBuildTarget.Linux)}");
        }

        // Used by TeamCity CI/CD, do not rename this function.
        [MenuItem("BitCraft/TeamCity/Tests/Fix FMOD Mac")]
        public static void FixFMODMacTests()
        {
            Debug.Log($"BuildHooksTests.FixFMODMac()");

            // Commented only the line below out after an fmod update. Does FMOD work fine on Mac now?
            // FMODUnity.EditorUtils.CallStartupMethodsWhenReady();

            // FMODUnity.EditorUtils.CheckBaseFolderGUID();
            // FMODUnity.EditorUtils.CheckMacLibraries();
        }

        [MenuItem("BitCraft/TeamCity/Tests/SetLifecyclePolicy 30 Days")]
        public static void SetLifecyclePolicy30DaysTests()
        {
            Debug.Log($"BuildHooksTests.SetLifecyclePolicy30DaysTests()");

            S3Config s3Config1 = S3Config.CreateForAddressableUploads();
            S3Config s3Config2 = S3Config.CreateForExecutableUploads();

            Debug.Log($"BuildHooksTests.SetLifecyclePolicy30DaysTests() : Calling SetLifecyclePolicy for CreateForAddressableUploads()");
            StaticFileDeploy.PutLifecycleConfiguration(s3Config1, 30);

            Debug.Log($"BuildHooksTests.SetLifecyclePolicy30DaysTests() : Calling SetLifecyclePolicy for CreateForExecutableUploads()");
            StaticFileDeploy.PutLifecycleConfiguration(s3Config2, 30);

        }

        // =======================================================
        // TeamCity Helpers
        // =======================================================
        public static void TeamCityMessageInfoTest()
        {
            var message = $"This is a test message";
            BuildHooks.TeamCityMessageInfo(message);
        }

        public static void TeamCityMessageErrorTest()
        {
            var message = $"This is a test message";
            BuildHooks.TeamCityMessageError(message);
        }

        public static void TeamCityMessageBuildStatusTest()
        {
            var message = $"https://github.com/clockworklabs/BitCraftClient";
            UnityEngine.Debug.Log($"Print : {message}");
            BuildHooks.TeamCityMessageBuildStatus(message);

            UnityEngine.Debug.Log("Print : https://www.google.com/");
            BuildHooks.TeamCityMessageBuildStatus("https://www.google.com/");
        }
    }
}