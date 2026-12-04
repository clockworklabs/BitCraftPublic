using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Steamworks;
using UnityEngine;

namespace BitCraft
{
    public static class SteamManager
    {
        public static event Action Initialized;
        public static bool IsInitialized { get; private set; }

        private const uint AppId = 3454650;
        private const uint DemoAppId = 3759360;
        private const uint PlaytestAppId = 3562740;
        private const string AuthTicketIdentity = "BitCraftApiServer";

        private static readonly Dictionary<string, string> LanguageCodeByLanguage = new()
        {
            //Based on https://partner.steamgames.com/doc/store/localization/languages
            { "arabic", "ar" },
            { "bulgarian", "bg" },
            { "schinese", "zh-CN" },
            { "tchinese", "zh-TW" },
            { "czech", "cs" },
            { "danish", "da" },
            { "dutch", "nl" },
            { "english", "en" },
            { "finnish", "fi" },
            { "french", "fr" },
            { "german", "de" },
            { "greek", "el" },
            { "hungarian", "hu" },
            { "indonesian", "id" },
            { "italian", "it" },
            { "japanese", "ja" },
            { "korean", "ko" },
            { "norwegian", "no" },
            { "polish", "pl" },
            { "portuguese", "pt-PT" },
            { "brazilian", "pt-BR" },
            { "romanian", "ro" },
            { "russian", "ru" },
            { "spanish", "es-ES" },
            { "latam", "es-419" },
            { "swedish", "sv" },
            { "thai", "th" },
            { "turkish", "tr" },
            { "ukrainian", "uk" },
            { "vietnamese", "vi" }
        };

        #region Private Methods

        private static string ToHexadecimalString(byte[] data) => BitConverter.ToString(data).Replace("-", "");

        private static async Task<bool> Init(int timeoutSeconds)
        {
            for (var attempt = 0; attempt < timeoutSeconds; attempt++)
            {
                try
                {
                    SteamClient.Init(AppId);
                    return true;
                }
                catch (Exception exception)
                {
                    Debug.LogError(exception);
                    await Task.Delay(TimeSpan.FromSeconds(1));
                }
            }

            Debug.LogError($"Failed to initialize SteamClient after {timeoutSeconds} seconds.");
            return false;
        }

        #endregion

        #region Public Methods

        public static async void Init()
        {
            if (IsInitialized || !await Init(20))
            {
                return;
            }

            IsInitialized = true;
            Initialized?.Invoke();
        }

        public static async Task<(string authTicket, string error)> GetAuthTicket()
        {
            if (!IsInitialized)
            {
                return (null, "Failed to authenticate with Steam, is Steam running?");
            }

            if (!SteamClient.IsLoggedOn)
            {
                return (null, "Failed to authenticate with Steam, are you signed in? is Steam experiencing an outage?");
            }

            try
            {
                var authTicket = await SteamUser.GetAuthTicketForWebApiAsync(AuthTicketIdentity);
                if (authTicket == null)
                {
                    return (null, "Failed to authenticate with Steam, is Steam experiencing an outage?");
                }

                return (ToHexadecimalString(authTicket.Data), null);
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                return (null, "Failed to authenticate with Steam due to an unexpected error, please restart Steam and try again.");
            }
        }

        public static void Shutdown()
        {
            if (!IsInitialized)
            {
                return;
            }

            try
            {
                SteamClient.Shutdown();
                IsInitialized = false;
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        public static string GetGameLanguageCode() => IsInitialized ? LanguageCodeByLanguage.TryGetValue(SteamApps.GameLanguage, out var languageCode) ? languageCode : "en" : null;

        public static ulong GetSteamId() => IsInitialized ? SteamClient.SteamId.Value : 0;

        public static bool IsOverlayEnabled() => IsInitialized && SteamUtils.IsOverlayEnabled;

        #endregion
    }
}