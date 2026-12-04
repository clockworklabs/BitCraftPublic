using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class AudioScreen : RishElement<AudioScreenProps>
        {
            protected override Element Render() => SettingsScreen.Create(
                screenName: "Audio",
                categories: new RishList<Category>
                {
                    new()
                    {
                        name = "General",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.AudioLocation.Name
                        }
                    },
                    new()
                    {
                        name = "Volume",
                        userPrefNames = new RishList<RishString>
                        {
                            UserPrefs.MasterVolume.Name,
                            UserPrefs.MusicVolume.Name,
                            UserPrefs.AmbienceVolume.Name,
                            UserPrefs.SfxVolume.Name,
                            UserPrefs.CraftingVolume.Name,
                            UserPrefs.UiVolume.Name,
                            UserPrefs.OtherPlayerVolume.Name,
                            UserPrefs.EnemyVolume.Name,
                        }
                    }
                },
                autoSave: true,
                onOverlay: Props.onOverlay);
        }

        [RishValueType]
        public struct AudioScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}