using UnityEditor;
using UnityEditor.Callbacks;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

public static class SwiftPostProcessor {
    [PostProcessBuild]
    public static void OnPostProcessBuild(BuildTarget buildTarget, string buildPath) {
#if UNITY_IOS
        if (buildTarget == BuildTarget.iOS) {
            // We need to construct our own PBX project path that correctly refers to the Bridging header
            // var projPath = PBXProject.GetPBXProjectPath(buildPath);
            var projPath = buildPath + "/Unity-iPhone.xcodeproj/project.pbxproj";
            var proj = new PBXProject();
            proj.ReadFromFile(projPath);

            var targetGuid = proj.GetUnityMainTargetGuid();
                
            //// Configure build settings
            proj.SetBuildProperty(targetGuid, "SWIFT_VERSION", "5.0");
            proj.SetBuildProperty(targetGuid, "ENABLE_BITCODE", "NO");
            proj.SetBuildProperty(targetGuid, "SWIFT_OBJC_BRIDGING_HEADER", "Libraries/_Project/Plugins/iOS/NativeUnityBridge/Source/BitCraft-Bridging-Header.h");
            //proj.SetBuildProperty(targetGuid, "SWIFT_OBJC_INTERFACE_HEADER_NAME", "BitCraft-Swift.h");
            //proj.SetBuildProperty(targetGuid, "DEFINES_MODULE", "YES");
            proj.AddBuildProperty(targetGuid, "LD_RUNPATH_SEARCH_PATHS", "@executable_path/Frameworks");

            var storyboardAssetPath = "Assets/_Project/Plugins/iOS/NativeUnityBridge/Source/ChatViewController/Main.storyboard";
            var storyboardPath = "Libraries/_Project/Plugins/iOS/NativeUnityBridge/Source/ChatViewController/Main.storyboard";

            // Copy into build directory
            FileUtil.CopyFileOrDirectory(storyboardAssetPath, buildPath + "/" + storyboardPath);
            // Add file to project
            proj.AddFileToBuild(targetGuid, proj.AddFile(storyboardPath, storyboardPath));

            var bgAssetPath = "Assets/_Project/StaticAssets/Sprites/UI/ContentBackground.png";
            var bgPath = "Libraries/_Project/Plugins/iOS/NativeUnityBridge/Source/ChatViewController/ContentBackground.png";
            FileUtil.CopyFileOrDirectory(bgAssetPath, buildPath + "/" + bgPath);
            proj.AddFileToBuild(targetGuid, proj.AddFile(bgPath, bgPath));

            // Add the MessageCell.xib to the project target
            var messageCellPath = "Libraries/_Project/Plugins/iOS/NativeUnityBridge/Source/ChatViewController/MessageCell.xib";
            var fileGuid = proj.AddFile(messageCellPath, messageCellPath);
            proj.AddFileToBuild(targetGuid, fileGuid);

            proj.WriteToFile(projPath);
        }
#endif
    }
}