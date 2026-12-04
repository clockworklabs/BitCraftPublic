#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using System;
using UnityEngine;

public static class AddressableBuild
{
    private static string BuildScript { get; set; } = "Assets/AddressableAssetsData/DataBuilders/BuildScriptPackedMode.asset";
    private static string SettingsAsset { get; set; } = "Assets/AddressableAssetsData/AddressableAssetSettings.asset";

    private static AddressableAssetSettings settings;

    public static void getSettingsObject(string settingsAsset)
    {
        // This step is optional, you can also use the default settings:
        //settings = AddressableAssetSettingsDefaultObject.Settings;

        settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(settingsAsset) as AddressableAssetSettings;

        if (settings == null)
        {
            Debug.LogError($"{settingsAsset} couldn't be found or isn't a settings object.");
        }

        Debug.Log($"AddressableBuild.getSettingsObject() : Settings.BuildAddressablesWithPlayerBuild : {settings.BuildAddressablesWithPlayerBuild.ToString()} -> {AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer.ToString()}");
    }

    public static AddressableAssetSettings GetDefaultSettings()
    {
        settings = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SettingsAsset) as AddressableAssetSettings;
        setProfile("Default");

        return settings;
    }

    static void setProfile(string profile)
    {
        string profileId = settings.profileSettings.GetProfileId(profile);
        if (String.IsNullOrEmpty(profileId))
        {
            Debug.LogWarning($"Couldn't find a profile named, {profile}, using current profile instead.");
        }
        else
        {
            settings.activeProfileId = profileId;
        }
    }

    static void setBuilder(IDataBuilder builder)
    {
        int index = settings.DataBuilders.IndexOf((ScriptableObject)builder);

        if (index > 0)
        {
            settings.ActivePlayerDataBuilderIndex = index;
        }
        else
        {
            Debug.LogWarning($"{builder} must be added to the DataBuilders list before it can be made active. Using last run builder instead.");
        }
    }


    static bool buildAddressableContent()
    {
        AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);

        bool success = string.IsNullOrEmpty(result.Error);

        if (!success)
        {
            Debug.LogError("Addressables build error encountered: " + result.Error);
        }
        return success;
    }

    static bool BuildAddressables(string profile)
    {
        getSettingsObject(SettingsAsset);
        setProfile(profile);
        IDataBuilder builderScript = AssetDatabase.LoadAssetAtPath<ScriptableObject>(BuildScript) as IDataBuilder;

        if (builderScript == null)
        {
            Debug.LogError(BuildScript + " couldn't be found or isn't a build script.");
            return false;
        }

        setBuilder(builderScript);

        return buildAddressableContent();

    }

    [MenuItem("BitCraft/Build Addressable/Local")]
    public static bool BuildAddressablesWithLocalProfile()
    {
        return BuildAddressables("Local");
    }

    [MenuItem("BitCraft/Build Addressable/Default")]
    public static bool BuildAddressablesWithDefaultProfile()
    {
        var isSuccessAddressable = BuildAddressables("Default");

        if (!isSuccessAddressable)
        {
            throw new Exception("AddressableBuild.BuildAddressablesWithDefaultProfile() : Failed to build addressables.");
        }

        return isSuccessAddressable;
    }

}

#endif
