using UnityEditor;

namespace BitCraft
{
    public static class EnableSteamSDKMenuItem
    {
        private const string MenuItemName = "BitCraft/Enable Steam SDK";

        [MenuItem(MenuItemName)]
        private static void ToggleEnableSteam()
        {
            EditorUserPrefs.EnableSteamSDK = !EditorUserPrefs.EnableSteamSDK;
        }

        [MenuItem(MenuItemName, true)]
        private static bool ToggleEnableSteamValidate()
        {
            Menu.SetChecked(MenuItemName, EditorUserPrefs.EnableSteamSDK);
            return true;
        }
    }
}