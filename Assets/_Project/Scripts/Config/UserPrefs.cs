using System;
using System.Collections.Generic;
using System.Linq;
using BitCraft.Multiplatform;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BitCraft
{
    public delegate void EmptyDelegate();

    public static class UserPrefs
    {
        //IMPORTANT: Changing this will create a new set of UserPrefs using default values
        public const string VersionPrefix = "EarlyAccess:";

        private static Dictionary<string, UserPref> AllPrefsByName { get; } = new();

        public static void Register(UserPref pref) => AllPrefsByName[pref.Name] = pref;

        public static UserPref Get(string name) => AllPrefsByName.GetValueOrDefault(name);

        // Runs after every field initializer above and below, so all prefs exist. Only subscribes to events.
        static UserPrefs()
        {
            BitCraft.VFX.ParticleEffects.LinkSettingsToggles();
        }

        #region Gameplay

        public static readonly UserPrefLanguage Language = new("Language", false);
        public static readonly UserPrefBool AutoCloseCraftModal = new("Automatically close window", true);
        public static readonly UserPrefBool AlwaysEnableAcceptHelpForNewCrafts = new("New craft accept help", false);
        public static readonly UserPrefEnum<UI.Randy.CraftingModal.RecipeSelector.Filter> NewCraftFilter = new("New craft filter", UI.Randy.CraftingModal.RecipeSelector.Filter.NoFilter);
        public static readonly UserPrefFloat ContextMenuDelay = new("Context menu", 0f, new Vector2(0f, 1f));
        public static readonly UserPrefBool EmoteAtCursor = new("Emote at cursor", false);
        public static readonly UserPrefBool LockMinimap = new("Lock minimap", false);
        public static readonly UserPrefInt MinimapRadius = new("Minimap Radius", UI.Randy.MinimapRadius.DefaultRadius, new Vector2Int(UI.Randy.MinimapRadius.MinRadius, BitCraft.UI.Randy.MinimapRadius.MaxRadius));
        public static readonly UserPrefBool CameraObjectCollision = new("Camera collision detection", true);
        public static readonly UserPrefBool ShowItemPileLabels = new("Dropped Items", true);
        public static readonly UserPrefBool ShowBuildingLabels = new("Buildings", true);
        public static readonly UserPrefBool OnlyShowLabelsForPersonalCrafts = new("Only show building labels for personal crafts", false);
        public static readonly UserPrefBool ShowCraftsRequiringHelp = new("Show crafts requiring help", false);
        public static readonly UserPrefBool ShowDeployableLabels = new("Deployables", true);
        public static readonly UserPrefBool ShowPlaceableLabels = new("Placeables", true);
        public static readonly UserPrefBool ShowTravelerLabels = new("Travelers", true);
        public static readonly UserPrefBool ShowProjectSiteLabels = new("Project Sites", true);
        public static readonly UserPrefBool ShowSignpostLabels = new("Signposts", true);
        public static readonly UserPrefBool ShowTimedResourceLabels = new("Timed Resources", true);
        public static readonly UserPrefBool ShowLabelsOnHover = new("Show On Hover", true);
        public static readonly UserPrefBool ShowNameTags = new("Show", true);
        public static readonly UserPrefBool CheapNameTags = new("Cheap", false);
        public static readonly UserPrefInt NameTagsDepth = new("Depth", 2, new Vector2Int(1, 10));
        public static readonly UserPrefInt NameTagsMaxDistance = new("Max distance", 400, new Vector2Int(100, 600));
        public static readonly UserPrefBool ProfanityFilter = new("Profanity filter", true);
        public static readonly UserPrefBool ShowDeployableRangeRadius = new("Show deployable range radius", false);
        public static readonly UserPrefBool AutoOpenStoragesInRange = new("Open nearby deploy storage", true);
        public static readonly UserPrefBool ShowExperienceBarOnCharacter = new("Show XP bar on character", false);
#if BITCRAFT_PRODUCTION && !UNITY_EDITOR
        public static readonly UserPrefBool EnableDebugKeys = new("Enable Debug F keys", false);
#else
        public static readonly UserPrefBool EnableDebugKeys = new("Enable Debug F keys", true);
#endif
        public static readonly UserPrefBool ShowQuickClimbHint = new("Show quick climb hint", true);
        public static readonly UserPrefBool ShowLootNotifications = new("Show loot notifications", true);
        public static readonly UserPrefFloat TooltipDelay = new("Tooltips", 0f, new Vector2(0f, 1f));
        public static readonly UserPrefBool TooltipAlwaysInteractable = new("Tooltips are always interactable", false);
        public static readonly UserPrefBool HideUnusedDeployables = new("Hide unused deployables", true);
        public static readonly UserPrefBool LockActionBar = new("Lock action bar", false);
        public static readonly UserPrefBool MilitaryTime = new("24 Hour Clock", false);
        public static readonly UserPrefBool RetaliateWhenAttacked = new("Retaliate when attacked", true);
        public static readonly UserPrefBool ReduceMotion = new("Reduce motion", false);

        #endregion

        #region Chat

        public static readonly UserPrefEnum<ChatTextSizeOption> ChatTextSize = new("Text Size", ChatTextSizeOption.Default, GetChatTextSizeOptionNames());
        public static readonly UserPrefBool ChatShowTimestamps = new("Show Timestamps", false);
        public static readonly UserPrefBool ChatShowChannelTag = new("Show Channel Tag", true);
        public static readonly UserPrefBool ChatShowInWorld = new("Show In-World Bubble", true);
        public static readonly UserPrefLanguage ChatLanguage = new("Chat Language", true);
        public static readonly UserPrefChatTab ChatTab0 = new("General", localByDefault: true, generalByDefault: true, lookingForGroupByDefault: true, tradeByDefault: true, channelsByDefault: true, whisperByDefault: true);
        public static readonly UserPrefChatTab ChatTab1 = new("Trade", lookingForGroupByDefault: true, tradeByDefault: true, whisperByDefault: true, channelsByDefault: true);
        public static readonly UserPrefChatTab ChatTab2 = new("System", systemByDefault: true, whisperByDefault: true, channelsByDefault: true);
        public static readonly UserPrefFloat ChatScaleMultiplier = new("Scale Multiplier", 1f, new Vector2(1, 2));

        // TODO: Eventually we can support a dynamic number of tabs
        public static UserPrefChatTab GetChatTab(int index) => index switch
        {
            0 => ChatTab0,
            1 => ChatTab1,
            2 => ChatTab2
        };

        #endregion

        #region Controls

        public static readonly UserPrefFloat CameraPanSensitivity = new("Camera pan sensitivity", 0.5f, new Vector2(0f, 1f));
        public static readonly UserPrefBool CameraPanSmoothing = new("Camera pan smoothing", true);
        public static readonly UserPrefBool ClickToMoveOnMinimap = new("Click to move on minimap", true);
        public static readonly UserPrefBool InvertedXAxis = new("Inverted X Axis", false);
        public static readonly UserPrefBool InvertedYAxis = new("Inverted Y Axis", false);
        public static readonly UserPrefFloat MouseWheelSensitivity = new("Mouse wheel sensitivity", 0.5f, new Vector2(0f, 1f));

        #endregion

        #region Graphics

        public const int MinRenderDistance = 16;
        public const int MaxRenderDistance = 36;

        public enum SeasonalWeatherOption { Disabled, Standard, Enhanced }
        public static readonly UserPrefEnum<SeasonalWeatherOption> SeasonalWeatherEffects = new("Seasonal weather effects", SeasonalWeatherOption.Standard);
        public static readonly UserPrefBool FallingSnow = new("Falling snow", true);
        public static readonly UserPrefBool SnowOnResources = new("Snow on resources", true);
        public static readonly UserPrefDisplayMode DisplayMode = new("Display mode", new[] { "Fullscreen", "Borderless", "Windowed" });
        public static readonly UserPrefInt EntityRadius = new("Render Distance", 30, new Vector2Int(MinRenderDistance, MaxRenderDistance));
        public static readonly UserPrefInt GrassDensity = new("Grass density", 30, new Vector2Int(0, 100));
        public static readonly UserPrefBool DisableParticles = new("Disable all particles", false);
        public static readonly UserPrefBool DisableBuildingParticles = new("Disable building particles", false);
        public static readonly UserPrefBool DisableResourceParticles = new("Disable resource particles", false);
        public static readonly UserPrefBool DisableBiomeParticles = new("Disable biome particles", false);
        public static readonly UserPrefBool DisableAtmosphericFog = new("Disable atmospheric fog", false);
        public static readonly UserPrefInt MaxFPS = new("Max FPS", 60, new Vector2Int(30, 360));
        public static readonly UserPrefInt UnfocusedFPS = new("Out of focus FPS limit", 60, new Vector2Int(10, 360));
        public static readonly UserPrefInt UIRefreshRate = new("UI Refresh Rate (FPS)", 30, new Vector2Int(30, 60));
        public static readonly UserPrefEnum<QualityOption> Quality = new("Quality", QualityOption.Low);
        public static readonly UserPrefFloat ShadowSoftness = new("Shadow softness", 0.66f, new Vector2(0f, 1));
        public static readonly UserPrefResolution Resolution = new("Resolution", Multi.IsDesktop ? Screen.resolutions.Length - 1 : -1);
        public static readonly UserPrefEnum<UIThemeOption> UITheme = new("Theme", UIThemeOption.Light);
        public static readonly UserPrefEnum<UIFontSizePresetOption> UIFontSizePreset = new("Font Size (Experimental)", UIFontSizePresetOption.Default);
        public static readonly UserPrefFloat UIOpacity = new("Windows Opacity", 1f, new Vector2(0.01f, 1));
        public static readonly UserPrefFloat ChatBackgroundOpacity = new("Background opacity", 0.9f, new Vector2(0.0f, 1f), 0.1f);
        public static readonly UserPrefFloat UnfocusedChatBackgroundOpacity = new("Unfocused background opacity", 0.3f, new Vector2(0.0f, 1f), 0.1f);
        public static readonly UserPrefFloat TrackingBackgroundOpacity = new("Tracking background opacity", 0.9f, new Vector2(0.0f, 1f), 0.1f);
        public static readonly UserPrefFloat XPNotificationBackgroundOpacity = new("XP notification background opacity", 0.3f, new Vector2(0.0f, 1f), 0.1f);
        public static readonly UserPrefFloat UIScale = new("Scale", 1f, new Vector2(0.5f, 1));
        public static readonly UserPrefBool VerticalSync = new("Vertical sync", false);
        public static readonly UserPrefBool SimplifyExcessCharacters = new("Simplify excess characters", true);
        public static readonly UserPrefInt MaxAnimatedCharacters = new("Max Animated Characters", 40, new Vector2Int(20, 300));
        public static readonly UserPrefInt MaxVisibleCharacters = new("Max Visible Characters", 60, new Vector2Int(20, 300));
        public static readonly UserPrefInt MaxVisiblePets = new("Max Visible Pets", 40, new Vector2Int(20, 300));
        public static readonly UserPrefFloat Brightness = new("Brightness", 0.5f, new Vector2(0.01f, 1f));
        public static readonly UserPrefBool ToggleBackgroundModeOnFocus = new("Toggle background mode on focus", false);

        #endregion

        #region Audio

        public static readonly UserPrefEnum<AudioLocationOption> AudioLocation = new("Audio location", AudioLocationOption.Player);
        public static readonly UserPrefVolume MasterVolume = new("Master");
        public static readonly UserPrefVolume MusicVolume = new("Music");
        public static readonly UserPrefVolume AmbienceVolume = new("Ambience");
        public static readonly UserPrefVolume SfxVolume = new("SFX");
        public static readonly UserPrefVolume UiVolume = new("UI");
        public static readonly UserPrefVolume CraftingVolume = new("Crafting/Gathering");
        public static readonly UserPrefVolume OtherPlayerVolume = new("Other Player", defaultValue: 10);
        public static readonly UserPrefVolume EnemyVolume = new("Enemy", defaultValue: 40);

        #endregion

        #region Map
        public static readonly UserPrefBool ShowClaimTrackers = new("Claims", true);
        public static readonly UserPrefBool ShowHomesteads = new("Homesteads", true);
        public static readonly UserPrefInt MinimumClaimTier = new("Min Tier", 1, new Vector2Int(1, 10));
        public static readonly UserPrefInt MaximumClaimTier = new("Max Tier", 10, new Vector2Int(1, 10));
        public static readonly UserPrefBool ShowWatchtowerTrackers = new("Watchtowers", false);
        public static readonly UserPrefBool ShowEmpireTerritory = new("Empires", false);
        public static readonly UserPrefBool AnimateMapTransition = new("Animate Map Transition", true);
        public static readonly UserPrefBool ShowWind = new("Wind", false);
        public static readonly UserPrefBool ShowBuildingAndDungeonTrackers = new("Buildings", true);
        public static readonly UserPrefBool ShowPlaceableTrackers = new("Placeables", true);
        public static readonly UserPrefBool ShowDeployableTrackers = new("Deployables", true);
        public static readonly UserPrefBool ShowTravelerTrackers = new("Travelers", true);
        #endregion

        #region Miscellaneous

        public static readonly UserPrefString SelectedServer = new("World", string.Empty);
        public static readonly UserPrefString DiscordToken = new("DiscordToken", string.Empty);

        public static readonly UserPrefInt ActionBarIndex = new("Action Bar Index", 0, new Vector2Int(0, UI.Randy.ActionBar.DrawersCount));

        #endregion

        #region Enums

        public enum ChatTextSizeOption
        {
            Small,
            Default,
            Large,
            ExtraLarge,
            ExtraExtraLarge
        }

        private static string[] GetChatTextSizeOptionNames() => ((ChatTextSizeOption[])Enum.GetValues(typeof(ChatTextSizeOption))).Select(v => v switch
        {
            ChatTextSizeOption.Small => "Small",
            ChatTextSizeOption.Default => "Default",
            ChatTextSizeOption.Large => "Large",
            ChatTextSizeOption.ExtraLarge => "Extra Large",
            ChatTextSizeOption.ExtraExtraLarge => "Extra Extra Large"
        }).ToArray();

        public enum QualityOption
        {
            Low,
            High,
            Ultra
        }

        public enum UIThemeOption
        {
            Light,
            Dark
        }

        public enum UIFontSizePresetOption
        {
            Default,
            Large,
            ExtraLarge
        }

        public enum AudioLocationOption
        {
            Player,
            Camera
        }

        #endregion

        #region Old UserPref Stuff

        public static event EmptyDelegate OnUserPrefsChanged;

        public static event Action<InputAction> KeybindingChanged;

        private static void SavePreferences()
        {
            PlayerPrefs.Save();
            OnUserPrefsChanged?.Invoke();
        }

        private static bool? _showingClaimsBorders;

        public static bool ShowingClaimsBorders
        {
            get
            {
                _showingClaimsBorders ??= PlayerPrefs.GetInt($"{VersionPrefix}ShowingClaimsBorders", 0) != 0;
                return _showingClaimsBorders.Value;
            }
            set
            {
                if (_showingClaimsBorders == value)
                {
                    return;
                }

                _showingClaimsBorders = value;
                PlayerPrefs.SetInt($"{VersionPrefix}ShowingClaimsBorders", value ? 1 : 0);

                SavePreferences();
            }
        }

        private static bool? _freeCamEnabled;
        public const bool DefaultFreeCamEnabled = true;

        public static bool FreeCamEnabled
        {
            get
            {
                _freeCamEnabled ??= PlayerPrefs.GetInt($"{VersionPrefix}FreeCamera", 1) != 0;
                return _freeCamEnabled.Value;
            }
            set
            {
                if (_freeCamEnabled == value)
                {
                    return;
                }

                _freeCamEnabled = value;
                PlayerPrefs.SetInt($"{VersionPrefix}FreeCamera", value ? 1 : 0);

                SavePreferences();
            }
        }

        private static bool? _showConstructionAlert;

        public static bool ShowConstructionAlert
        {
            get
            {
                if (!_showConstructionAlert.HasValue)
                {
                    _showConstructionAlert = PlayerPrefs.GetInt($"{VersionPrefix}ShowConstructionAlert", 1) != 0;
                }

                return _showConstructionAlert.Value;
            }
            set
            {
                if (_showConstructionAlert.HasValue && _showConstructionAlert.Value == value)
                {
                    return;
                }

                _showConstructionAlert = value;
                PlayerPrefs.SetInt($"{VersionPrefix}ShowConstructionAlert", value ? 1 : 0);

                SavePreferences();
            }
        }

        private static string _email;

        public static string Email
        {
            get
            {
                if (string.IsNullOrEmpty(_email))
                {
                    _email = PlayerPrefs.GetString($"{VersionPrefix}Email", string.Empty);
                }

                return _email;
            }
            set
            {
                if (_email == value)
                {
                    return;
                }

                _email = value;
                PlayerPrefs.SetString($"{VersionPrefix}Email", value);

                SavePreferences();
            }
        }

        public static string ApiServerUrl => Config.ApiServerUrl;
        private static string LegacyAuthTokenKey => $"{VersionPrefix}{ApiServerUrl}:{Email}:AuthToken";
        private static string AuthTokenKey => $"Release:{ApiServerUrl}:{Email}:AuthToken";


        public static string AuthToken
        {
            get => PlayerPrefs.GetString(AuthTokenKey, string.Empty);
            set
            {
                PlayerPrefs.DeleteKey(LegacyAuthTokenKey);
                PlayerPrefs.SetString(AuthTokenKey, value);

                SavePreferences();
            }
        }

        public static void SaveInputActionOverrides(InputAction inputAction)
        {
            PlayerPrefs.SetString($"{VersionPrefix}BindingOverrides_{inputAction.id}", inputAction.SaveBindingOverridesAsJson());
            KeybindingChanged?.Invoke(inputAction);
        }

        public static string LoadInputActionOverrides(InputAction inputAction) => PlayerPrefs.GetString($"{VersionPrefix}BindingOverrides_{inputAction.id}", string.Empty);

        private static void SetArray(HexCoordinates[] arr, string key)
        {
            var l = arr?.Length ?? 0;
            PlayerPrefs.SetInt(key, l);
            for (var i = 0; i < l; i++)
            {
                var val = arr[i];
                PlayerPrefs.SetInt($"{key}{i}x", val.X);
                PlayerPrefs.SetInt($"{key}{i}z", val.Z);
                PlayerPrefs.SetInt($"{key}{i}d", (int)val.Dimension);
            }
        }

        private static HexCoordinates[] GetArrayHexCoordinates(string key)
        {
            var l = PlayerPrefs.GetInt(key, 0);
            if (l <= 0)
            {
                return Array.Empty<HexCoordinates>();
            }

            var pins = new List<HexCoordinates>(l);
            for (var i = 0; i < l; i++)
            {
                var keyx = $"{key}{i}x";
                var keyz = $"{key}{i}z";
                var keyd = $"{key}{i}d";
                if (PlayerPrefs.HasKey(keyx) && PlayerPrefs.HasKey(keyz))
                {
                    pins.Add(new HexCoordinates(PlayerPrefs.GetInt(keyx), PlayerPrefs.GetInt(keyz), (uint)PlayerPrefs.GetInt(keyd)));
                }
            }

            return pins.ToArray();
        }

        #endregion
    }
}
