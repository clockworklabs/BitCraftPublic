using System;
using UnityEditor;
using UnityEngine;

namespace BitCraft
{
    // Always provided by TeamCity Jobs as "env.BUILD_NUMBER"
    public static class TeamCityConfigs
    {
        public static string GitBranchName => GetFromEnvironmentVariableOrThrow("GIT_BRANCH").Replace("pull/", "pr").Replace('/', '-'); // Example: pull/4672 -> pr4672
        public static string BuildNumber => GetFromEnvironmentVariableOrThrow("BUILD_NUMBER");
        public static string CommitHashId => GetFromEnvironmentVariableOrThrow("BUILD_VCS_NUMBER");

        public static string GetFromEnvironmentVariableOrThrow(string key)
        {
            Debug.Log($"S3Config.GetFromEnvironmentVariableOrThrow() : Application.isBatchMode : {Application.isBatchMode}");

            // Use Editor Preference Values for local testing so that we don't have to call TeamCity all the time during development
            // Ignore this if batch mode - we are executing from TeamCity or Unity Clouds.
            if (!Application.isBatchMode)
            {
                var testValue = EditorPrefs.GetString(key, string.Empty);

                if (!string.IsNullOrWhiteSpace(testValue))
                {
                    Debug.Log($"S3Config.GetFromEnvironmentVariableOrThrow() : Found a value for {key} from EditorPrefs. {Application.isBatchMode}");
                    return testValue;
                }
                else
                {
                    return key;
                }
            }

            var value = Environment.GetEnvironmentVariable(key);

            if (string.IsNullOrWhiteSpace(value))
            {
                throw new Exception($"S3Config.GetFromEnvironmentVariableOrThrow() : Environment Variable is undefined for key : '{key}'");
            }

            Debug.Log($"S3Config.GetFromEnvironmentVariableOrThrow() : Found a value for {key} from EnvironmentVariables.");
            return value;
        }
    }
}