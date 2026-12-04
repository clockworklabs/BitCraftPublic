using UnityEngine;

public class BuildVersion : ScriptableObject
{
    // Update version in instance of this object
    public string Version = "Pre-Alpha-X.X.X";
    public string GitHash = "";
    public uint BuildNumber;

    public string DisplayString => $"{Version}{(string.IsNullOrEmpty(GitHash) ? "" : "-" + GitHash)}";

    private static BuildLabel _label;
    private static BuildLabel Label
    {
        get
        {
            if (_label == null)
            {
                _label = FindObjectOfType<BuildLabel>();
            }

            return _label;
        }
    }

    public static string StaticVersion => Label != null ? Label.Version.Version : null;
    public static string StaticGitHash => Label != null ? Label.Version.GitHash : null;
    public static string StaticDisplayString => Label != null ? Label.Version.DisplayString : null;
    public static uint StaticBuildNumber => Label != null ? Label.Version.BuildNumber : 0;
}