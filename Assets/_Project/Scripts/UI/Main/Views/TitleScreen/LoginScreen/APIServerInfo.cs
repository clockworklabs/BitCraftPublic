using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class APIServerInfo : RishElement<APIServerInfoProps, APIServerInfoState>, IPropsListener, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                Config.OnActiveServerChanged += Config_OnActiveServerChanged;
            }

            void IMountingListener.ElementWillUnmount()
            {
                Config.OnActiveServerChanged -= Config_OnActiveServerChanged;
            }

            private void Config_OnActiveServerChanged()
            {
                SetupApiServerStatus();
            }

            void IPropsListener.PropsDidChange()
            {
                SetupApiServerStatus();
            }

            void IPropsListener.PropsWillChange()
            {
            }

            protected override Element Render() => VStack.Create(
                gap: 3,
                children: new Children
                {
                    State.emailAuthenticationEnabled.HasValue && State.steamAuthenticationEnabled.HasValue
                        ? Props.isLoggedIn
                            ? HStack.Create(
                                className: new ClassName
                                {
                                    "align-self-center",
                                    "align-items-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    SimpleInfo.Create(text: State.steamAuthenticationEnabled.Value ? "Requires being logged into a Steam account that owns the game." : "No Steam required to continue."),
                                    P.Create(
                                        className: State.steamAuthenticationEnabled.Value ? "text-green" : "text-red",
                                        text: State.steamAuthenticationEnabled.Value ? "Steam authentication enabled" : "Steam authentication disabled")
                                })
                            : HStack.Create(
                                className: new ClassName
                                {
                                    "align-self-center",
                                    "align-items-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    SimpleInfo.Create(text: State.emailAuthenticationEnabled.Value ? "Enter a valid email check your inbox for an access code." : "Enter any text for email and access code."),
                                    P.Create(
                                        className: State.emailAuthenticationEnabled.Value ? "text-green" : "text-red",
                                        text: State.emailAuthenticationEnabled.Value ? "Email authentication enabled" : "Email authentication disabled")
                                })
                        : P.Create(
                            className: new ClassName
                            {
                                "text-center",
                                "text-red"
                            },
                            text: "Unable to get config, is the API server running?")
                }
            );

            private async void SetupApiServerStatus()
            {
                SetEmailAuthenticationEnabled(null);
                SetSteamAuthenticationEnabled(null);

                try
                {
                    var response = await ApiServerManager.GetConfig();
                    if (!response.HasError)
                    {
                        SetEmailAuthenticationEnabled(response.Result.emailAuthenticationEnabled);
                        SetSteamAuthenticationEnabled(response.Result.steamAuthenticationEnabled);
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                }
            }
        }

        [RishValueType]
        public struct APIServerInfoProps
        {
            public bool isLoggedIn;
        }

        [RishValueType]
        public struct APIServerInfoState
        {
            public bool? emailAuthenticationEnabled;
            public bool? steamAuthenticationEnabled;
        }
    }
}