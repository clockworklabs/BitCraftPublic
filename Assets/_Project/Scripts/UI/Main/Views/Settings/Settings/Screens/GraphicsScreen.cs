using System;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class SettingsContent
    {
        private partial class GraphicsScreen : RishElement<GraphicsScreenProps>
        {
            protected override Element Render()
            {
                var general = new RishList<RishString>
                {
                    UserPrefs.DisplayMode.Name,
                    UserPrefs.Resolution.Name,
                    UserPrefs.Quality.Name,
                    UserPrefs.ShadowSoftness.Name,
                    UserPrefs.EntityRadius.Name,
                    UserPrefs.GrassDensity.Name,
                    UserPrefs.MaxFPS.Name,
                    UserPrefs.UnfocusedFPS.Name,
                    UserPrefs.UIRefreshRate.Name,
                    UserPrefs.ToggleBackgroundModeOnFocus.Name,
                    UserPrefs.VerticalSync.Name,
                    UserPrefs.SimplifyExcessCharacters.Name,
                    UserPrefs.MaxAnimatedCharacters.Name,
                    UserPrefs.MaxVisibleCharacters.Name,
                    UserPrefs.MaxVisiblePets.Name,
                    UserPrefs.Brightness.Name,
                };
                if (GlobalSnowStartup.SeasonalWeatherAvailable)
                {
                    general.Add(UserPrefs.SeasonalWeatherEffects.Name);
                    general.Add(UserPrefs.FallingSnow.Name);
                    general.Add(UserPrefs.SnowOnResources.Name);
                }

                return SettingsScreen.Create(
                    screenName: "Graphics",
                    categories: new RishList<Category>
                    {
                        new()
                        {
                            name = "General",
                            userPrefNames = general
                        },
                        new()
                        {
                            name = "Particles",
                            userPrefNames = new RishList<RishString>
                            {
                                UserPrefs.DisableParticles.Name,
                                UserPrefs.DisableBuildingParticles.Name,
                                UserPrefs.DisableResourceParticles.Name,
                                UserPrefs.DisableBiomeParticles.Name,
                                UserPrefs.DisableAtmosphericFog.Name,
                            }
                        },
                        new()
                        {
                            name = "User Interface",
                            userPrefNames = new RishList<RishString>
                            {
                                UserPrefs.UITheme.Name,
                                UserPrefs.UIFontSizePreset.Name,
                                UserPrefs.UIScale.Name,
                                UserPrefs.UIOpacity.Name,
                                UserPrefs.TrackingBackgroundOpacity.Name,
                                UserPrefs.XPNotificationBackgroundOpacity.Name,
                            }
                        }
                    },
                    onOverlay: Props.onOverlay);
            }
        }

        [RishValueType]
        public struct GraphicsScreenProps
        {
            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }
    }
}