using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using DevAccelerationSystem.Core;
using DevAccelerationSystem.ProjectCompilationCheck;
using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.Compilation;
using UnityEngine;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace BitCraft.CompilationCheck
{
    public static class BatchModeRunner
    {
        private const string LoggerName = "BitCraftCompilationCheck";
        private const string ConfigAssetPath = "Assets/_Project/Tools/BuildTools/Editor/DevAccelerationSystem/ProjectCompilationConfig.asset";
        private const string LinuxDevelopmentConfigName = "LinuxDevelopment";

        public static void Run()
        {
            var logger = new DefaultUnityLogger(LoggerName, 30000);

            try
            {
                var args = new CommandLineArgsParser();
                if (!args.IsValid)
                {
                    logger.Error("Invalid command line arguments.");
                    EditorApplication.Exit(1);
                    return;
                }

                var configName = args["-configName"];
                if (string.IsNullOrWhiteSpace(configName))
                {
                    configName = "RunAll";
                }

                var configs = LoadCompilationConfigs(logger);
                var configsToRun = configName == "RunAll"
                    ? configs
                    : configs.Where(config => config.Name == configName).ToList();

                if (configsToRun.Count == 0)
                {
                    logger.Error($"Could not find a compilation config named '{configName}'.");
                    EditorApplication.Exit(1);
                    return;
                }

                var output = RunCompilationChecks(configsToRun, logger);

                var outputPath = args["-compilationOutput"];
                if (!string.IsNullOrWhiteSpace(outputPath))
                {
                    FileUtility.SaveAsJson(output, outputPath, false, false);
                }

                var exitCode = output.Results.Any(result => result.ErrorsCount > 0) ? 1 : 0;
                EditorApplication.Exit(exitCode);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                EditorApplication.Exit(1);
            }
        }

        private static CompilationOutput RunCompilationChecks(List<CompilationConfig> configs, DefaultUnityLogger logger)
        {
            var stopwatch = Stopwatch.StartNew();
            var results = new List<CompilationResult>(configs.Count);

            logger.Info($"Running compilation check for: {string.Join(";", configs.Select(config => config.Name))}");

            foreach (var config in configs)
            {
                results.Add(RunCompilationCheck(config, logger));
            }

            stopwatch.Stop();

            return new CompilationOutput
            {
                Results = results,
                Stats = new CompilationStats
                {
                    Name = LoggerName,
                    CompilationTotalMs = stopwatch.ElapsedMilliseconds,
                },
                Logs = logger.ToString(),
            };
        }

        private static CompilationResult RunCompilationCheck(CompilationConfig config, DefaultUnityLogger logger)
        {
            var result = new CompilationResult
            {
                ProjectCompilationSettingName = config.Name,
                CompilationConfig = config,
            };

            if (!config.Enabled)
            {
                logger.Warning($"Skipping disabled compilation config '{config.Name}'.");
                return result;
            }

            if (!config.Target.IsBuildTargetSupported())
            {
                result.ErrorsCount = 1;
                result.ErrorsList = $"[1]: Unity module {config.Target} is not installed.\n";
                logger.Error($"Build target '{config.Target}' is not supported on this Unity installation.");
                return result;
            }

            var buildTargetGroup = ResolveBuildTargetGroup(config.Target);
            logger.Info($"Compiling '{config.Name}' for target '{config.Target}' with build target group '{buildTargetGroup}'.");

            var playerScriptAssemblyPath = PrepareOutputDirectory(config.Target);
            var stopwatch = Stopwatch.StartNew();

            void OnAssemblyCompilationFinished(string assemblyPath, CompilerMessage[] messages)
            {
                foreach (var message in messages)
                {
                    if (message.type != CompilerMessageType.Error)
                    {
                        continue;
                    }

                    result.ErrorsCount++;
                    result.ErrorsList += $"[{result.ErrorsCount}]: {message.message}\n";
                }
            }

            try
            {
                CompilationPipeline.assemblyCompilationFinished -= OnAssemblyCompilationFinished;
                CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompilationFinished;

                var settings = new ScriptCompilationSettings
                {
                    group = buildTargetGroup,
                    target = config.Target,
                    options = config.Option,
                    extraScriptingDefines = config.ExtraScriptingDefines,
                };

                result.UnityCompilationResult = PlayerBuildInterface.CompilePlayerScripts(settings, playerScriptAssemblyPath);
            }
            finally
            {
                CompilationPipeline.assemblyCompilationFinished -= OnAssemblyCompilationFinished;
                stopwatch.Stop();
                result.CompilationStats = new CompilationStats
                {
                    Name = config.Name,
                    CompilationTotalMs = stopwatch.ElapsedMilliseconds,
                };
            }

            if (result.ErrorsCount > 0)
            {
                logger.Error($"Compilation failed for '{config.Name}' with {result.ErrorsCount} error(s).");
            }
            else
            {
                logger.Info($"Compilation succeeded for '{config.Name}'.");
            }

            return result;
        }

        private static List<CompilationConfig> LoadCompilationConfigs(DefaultUnityLogger logger)
        {
            var configAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(ConfigAssetPath);
            if (configAsset == null)
            {
                throw new FileNotFoundException($"Could not load compilation config asset at '{ConfigAssetPath}'.");
            }

            var field = configAsset.GetType().GetField("CompilationConfigs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field?.GetValue(configAsset) is not IEnumerable configs)
            {
                throw new MissingFieldException(configAsset.GetType().FullName, "CompilationConfigs");
            }

            var output = configs.Cast<object>().OfType<CompilationConfig>().ToList();
            AddSyntheticLinuxConfig(output, logger);
            logger.Info($"Loaded {output.Count} compilation config(s) from '{ConfigAssetPath}'.");
            return output;
        }

        private static void AddSyntheticLinuxConfig(List<CompilationConfig> configs, DefaultUnityLogger logger)
        {
            if (configs.Any(config => config.Name == LinuxDevelopmentConfigName))
            {
                return;
            }

            var template = configs.FirstOrDefault(config => config.Name == "MacDevelopment")
                ?? configs.FirstOrDefault(config => config.Name == "Windows64Development")
                ?? configs.FirstOrDefault();

            if (template == null)
            {
                return;
            }

            configs.Add(new CompilationConfig
            {
                Name = LinuxDevelopmentConfigName,
                Enabled = template.Enabled,
                Option = template.Option,
                Target = BuildTarget.StandaloneLinux64,
                ExtraScriptingDefines = template.ExtraScriptingDefines?.ToArray(),
            });

            logger.Info($"Added synthetic compilation config '{LinuxDevelopmentConfigName}' for target '{BuildTarget.StandaloneLinux64}'.");
        }

        private static BuildTargetGroup ResolveBuildTargetGroup(BuildTarget target)
        {
            var buildTargetGroup = BuildPipeline.GetBuildTargetGroup(target);
            if (buildTargetGroup != BuildTargetGroup.Unknown)
            {
                return buildTargetGroup;
            }

            return target switch
            {
                BuildTarget.StandaloneOSX => BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows => BuildTargetGroup.Standalone,
                BuildTarget.StandaloneWindows64 => BuildTargetGroup.Standalone,
                BuildTarget.StandaloneLinux64 => BuildTargetGroup.Standalone,
                _ => BuildTargetGroup.Unknown,
            };
        }

        private static string PrepareOutputDirectory(BuildTarget target)
        {
            var directoryPath = Path.Combine(Directory.GetCurrentDirectory(), "Library", "ScriptAssemblies", "PlayerBuildInterface", target.ToString());

            if (Directory.Exists(directoryPath))
            {
                Directory.Delete(directoryPath, true);
            }

            Directory.CreateDirectory(directoryPath);
            return directoryPath;
        }
    }
}