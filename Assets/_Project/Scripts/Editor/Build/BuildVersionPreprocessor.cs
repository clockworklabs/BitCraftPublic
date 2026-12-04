using System;
using UnityEditor;
using UnityEngine;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

class BuildVersionPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder { get => 0; }

    public void OnPreprocessBuild(BuildReport report)
    {
        var buildTarget = report.summary.platform;

        var currentBuild = buildTarget == BuildTarget.iOS
            ? PlayerSettings.iOS.buildNumber
            : PlayerSettings.Android.bundleVersionCode.ToString();

        try
        {
            var build = Convert.ToInt32(currentBuild) + 1;

            if (buildTarget == BuildTarget.iOS)
            {
                PlayerSettings.iOS.buildNumber = "" + build + "";
                Debug.Log("Bundleversioncode: " + PlayerSettings.iOS.buildNumber + " Version: " +
                          PlayerSettings.bundleVersion);
            }
            else if (buildTarget == BuildTarget.Android)
            {
                PlayerSettings.Android.bundleVersionCode = build;
                Debug.Log("Bundleversioncode: " + PlayerSettings.Android.bundleVersionCode +
                          " Version " + PlayerSettings.bundleVersion);
            }

            AssetDatabase.SaveAssets(); // should only be project version
        }
        catch (Exception e)
        {
            Debug.LogError(e);
            Debug.LogError("AutoIncrementBuildVersion script failed");
        }
    }
}