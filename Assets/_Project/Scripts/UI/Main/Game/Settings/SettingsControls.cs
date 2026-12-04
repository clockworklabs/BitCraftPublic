using RishUI;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class SettingsControls : RishElement<SettingsControlsProps>
    {
        protected override Element Render()
        {
            var children = new Children();

            foreach (var userPrefName in Props.userPrefs)
            {
                if (string.IsNullOrWhiteSpace(userPrefName)) continue;
                var userPref = UserPrefs.Get(userPrefName);
                if (userPref == null)
                {
                    Debug.LogError($"Failed to get UserPref '{userPrefName}'");
                    continue;
                }

                children.Add(userPref switch
                {
                    UserPrefBool => UserPrefToggle.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefEnum<UserPrefs.QualityOption> => UserPrefQualitySlider.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefLanguage => UserPrefLanguageDropdown.Create(userPrefName: userPref.Name),
                    UserPrefEnum => UserPrefDropdown.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefVolume => UserPrefVolumeSlider.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefFloat => UserPrefFloatSlider.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefInt => UserPrefIntSlider.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave),
                    UserPrefString => UserPrefTextInput.Create(
                        userPrefName: userPref.Name,
                        autoSave: Props.autoSave)
                });
            }

            return VStack.Create(gap: 2, children: children);
        }
    }

    [RishValueType]
    public struct SettingsControlsProps
    {
        public bool autoSave;
        public RishList<RishString> userPrefs;
    }
}