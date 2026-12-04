using System;
using UnityEngine;
#if BITCRAFT_DISCORD
using Discord.Sdk;
#endif

namespace BitCraft
{
    // Discord rich presence / login via the Discord Social SDK. Without the SDK (BITCRAFT_DISCORD undefined)
    // this component does nothing.
    public class DiscordManager : MonoBehaviour
    {
        public DiscordConfig Config;

#if BITCRAFT_DISCORD
        // The thing.
        private Client _client;
        private Call activeCall_;

        // OAuth2 state
        private string _codeVerifier;
        private string _oauth2State;

        private string _token;

        private void OnEnable()
        {
            ResetClient();
        }

        private void OnDisable()
        {
            _client.Disconnect();
        }

        private void OnDestroy()
        {
            _client?.Dispose();
            _client = null;
        }

        private void ResetClient()
        {
            _token = UserPrefs.DiscordToken.Value;

            if (_client != null)
            {
                _client.Disconnect();
            }
            else
            {
                _client = new Client();
            }

            // if (string.IsNullOrEmpty(_token))
            // {
            //     GetToken();
            // }
            // else
            // {
            //     _client.UpdateToken(AuthorizationTokenType.Bearer, _token, (result) =>
            //     {
            //         _client.Connect();
            //     });
            // }

            _client.SetApplicationId(Config.applicationId);
            _client.SetStatusChangedCallback(OnStatusChanged);
            _client.AddLogCallback(OnLog, LoggingSeverity.Error);

            //Note: this bypasses client connection
            OnReady();
        }

        private void OnLog(string message, LoggingSeverity severity)
        {
            Debug.Log($"[Discord] Log: {severity} - {message}");
        }

        private void OnStatusChanged(Client.Status status, Client.Error error, int errorDetail)
        {
            Debug.Log($"[Discord] SetStatusChangedCallback {status} {error} {errorDetail}");
            if (_client == null)
            {
                return;
            }

            switch (status)
            {
                case Client.Status.Ready:
                    OnReady();
                    break;
                case Client.Status.Disconnected:
                    OnDisconnected();
                    break;
            }
        }

        private void OnReady()
        {
            SetRichPresence();
        }

        private void SetRichPresence()
        {
            var activity = new Activity();
            activity.SetName("BitCraft Online");
            activity.SetType(ActivityTypes.Playing);
            activity.SetSupportedPlatforms(ActivityGamePlatforms.Desktop);
            _client.UpdateRichPresence(activity, (result) =>
            {
                Debug.Log($"UpdateRichPresence: {result.Successful()} {result.Error()}");
            });
        }

        private void OnDisconnected()
        {
            Debug.Log("Discord disconnected");
        }

        private void GetToken()
        {
            var args = new AuthorizationArgs();
            var codeVerifier = _client.CreateAuthorizationCodeVerifier();
            _codeVerifier = codeVerifier.Verifier();
            args.SetClientId(Config.applicationId);
            args.SetScopes(Client.GetDefaultPresenceScopes());
            args.SetCodeChallenge(codeVerifier.Challenge());
            _client.Authorize(args, OnAuthorizeResult);
        }

        private void OnAuthorizeResult(ClientResult result, string code, string redirectUri)
        {
            // Debug.Log($"Authorization result: [{result.Error()}] [{code}] [{redirectUri}]");
            if (!result.Successful())
            {
                return;
            }
            GetTokenFromCode(code, redirectUri);
        }

        private void GetTokenFromCode(string code, string redirectUri)
        {
            var client = _client;

            client?.GetToken(Config.applicationId,
                code,
                _codeVerifier,
                redirectUri,
                (result, token, refreshToken, tokenType, expiresIn, scope) =>
                {
                    if (token != "")
                    {
                        OnReceivedToken(token);
                    }
                    else
                    {
                        OnRetrieveTokenFailed();
                    }
                });
        }

        private void OnReceivedToken(string token)
        {
            _token = token;
            _client.UpdateToken(
                AuthorizationTokenType.Bearer, token, (result) => { _client.Connect(); });

            //save in user prefs
            UserPrefs.DiscordToken.TargetValue = _token;
            UserPrefs.DiscordToken.Apply();
            UserPrefs.DiscordToken.Save();
        }

        private void OnRetrieveTokenFailed() { _token = "Failed to retrieve token"; }

#endif
    }

}