#if UNITY_EDITOR
using UnityEditor;

namespace BitCraft
{
    public static class EditorUserPrefs
    {
        public static bool EnableSteamSDK
        {
            get => EditorPrefs.GetBool(nameof(EnableSteamSDK), false);
            set => EditorPrefs.SetBool(nameof(EnableSteamSDK), value);
        }

        public static bool EnableVerboseLogs
        {
            get => EditorPrefs.GetBool(nameof(EnableVerboseLogs), false);
            set => EditorPrefs.SetBool(nameof(EnableVerboseLogs), value);
        }
    }
}
#endif