using UnityEditor;
using UnityEditor.Callbacks;

#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

public static class LaunchScreenPostProcessor
{
    [PostProcessBuild]
    public static void OnPostProcessBuild(BuildTarget buildTarget, string buildPath)
    {
#if UNITY_IOS
        if (buildTarget == BuildTarget.iOS) {
            // We need to construct our own PBX project path that corrently refers to the Bridging header
            // var projPath = PBXProject.GetPBXProjectPath(buildPath);
            var projPath = buildPath + "/Unity-iPhone.xcodeproj/project.pbxproj";
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);

            var targetGuid = proj.GetUnityMainTargetGuid(); 
                
            var assetPath = "Assets/_Project/StaticAssets/Sprites/UI/world-illustration-compressed.png";
            var path = "Libraries/_Project/Plugins/iOS/world-illustration-compressed.png";
            FileUtil.CopyFileOrDirectory(assetPath, buildPath + "/" + path);
            proj.AddFileToBuild(targetGuid, proj.AddFile(path, path));

            proj.WriteToFile(projPath);
        }
#endif
    }
}