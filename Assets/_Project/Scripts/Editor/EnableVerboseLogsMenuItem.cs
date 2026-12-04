using UnityEditor;

namespace BitCraft
{
    public static class EnableVerboseLogsMenuItem
    {
        private const string MenuItemName = "BitCraft/Enable Verbose Logs";

        [MenuItem(MenuItemName)]
        private static void ToggleEnableVerboseLogs()
        {
            EditorUserPrefs.EnableVerboseLogs = !EditorUserPrefs.EnableVerboseLogs;
        }

        [MenuItem(MenuItemName, true)]
        private static bool ToggleEnableVerboseLogsValidate()
        {
            Menu.SetChecked(MenuItemName, EditorUserPrefs.EnableVerboseLogs);
            return true;
        }
    }
}