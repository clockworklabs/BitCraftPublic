using System;
using System.Collections;
using BitCraft.Spacetime;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class LoggedIn : RishElement<LoggedInProps, LoggedInState>, IMountingListener, IPropsListener
        {
            private Coroutine LinkingToSteamTextCoroutine = null;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.OnDisconnect += SpaceTimeService_OnDisconnect;

                SteamManager.Initialized += SteamManager_OnInitialized;
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.OnDisconnect -= SpaceTimeService_OnDisconnect;
                if (LinkingToSteamTextCoroutine != null)
                {
                    SharedGameObject.Instance.StopCoroutine(LinkingToSteamTextCoroutine);
                    LinkingToSteamTextCoroutine = null;
                }

                SteamManager.Initialized -= SteamManager_OnInitialized;
            }

            void IPropsListener.PropsDidChange()
            {
#if UNITY_EDITOR
                if (UnityEditor.EditorPrefs.GetBool(EditorPrefsKeys.QUICKSTART_AUTO_LOGIN, false))
                {
                    OnEnterBitCraftButtonClicked();
                }

                if (!EditorUserPrefs.EnableSteamSDK)
                {
                    SetIsSteamInitialized(true);
                    return;
                }
#endif
                SetIsSteamInitialized(SteamManager.IsInitialized);
                SetLinkingToSteamText("Linking To Steam");
                if (LinkingToSteamTextCoroutine == null)
                {
                    var start = Time.realtimeSinceStartup;

                    IEnumerator updateLinkingToSteamText()
                    {
                        while (!SteamManager.IsInitialized)
                        {
                            var elapsed = Time.realtimeSinceStartup - start;
                            if (elapsed > 20)
                            {
                                SetErrorMessage("This is taking longer than expected. Try restarting steam and running the game again.");
                            }

                            var repeat = (int)(Time.realtimeSinceStartup % 4);
                            var newText = $"Linking To Steam{{0}}|~{new String('.', repeat)}";
                            SetLinkingToSteamText(newText);
                            yield return new WaitForSeconds(0.1f);
                        }
                    }

                    LinkingToSteamTextCoroutine = SharedGameObject.Instance.StartCoroutine(updateLinkingToSteamText());
                }
            }
            void IPropsListener.PropsWillChange() { }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "p-7",
                    "text-center"
                },
                gap: 3,
                children: new Children
                {
                    H3.Create(
                        className: new ClassName
                        {
                            "text-center",
                            "text-sand"
                        },
                        text: "Welcome"),
                    H6.Create(
                        className: "text-white",
                        text: PartiallyCensorEmail(Props.email)),
                    Image.Create(
                        className: "alpha-2",
                        spriteAddress: "UI/title-menu-content-divider"),
                    !State.errorMessage.IsEmpty
                        ? P.Create(
                            className: "text-red",
                            text: State.errorMessage)
                        : Element.Null,
                    ServerPicker.Create(overlayAction: Props.overlayAction),
                    LargeButton.Create(
                        label: State.isSteamInitialized ? "Enter BitCraft" : State.linkingToSteamText,
                        disabled: State.isAwaitingResponse || !State.isSteamInitialized,
                        action: OnEnterBitCraftButtonClicked),
                    LargeButton.Create(
                        type: LargeButton.Type.Secondary,
                        label: "Log Out",
                        disabled: State.isAwaitingResponse,
                        action: OnLogOutButtonClicked),
                    Image.Create(
                        className: "alpha-2",
                        spriteAddress: "UI/title-menu-content-divider"),
#if !BITCRAFT_PRODUCTION
                    TextInput.Create(
                        className: "flex-grow-1",
                        value: State.impersonateEmail,
                        alignment: TextAlignment.Center,
                        displayValue: "Impersonate email",
                        displayValueIsPlaceholder: true,
                        onChange: SetImpersonateEmail),
#endif
                });

            private void SpaceTimeService_OnDisconnect(DbConnection dbConnection, Exception exception) => SetIsAwaitingResponse(false);

            private static string PartiallyCensorEmail(string email)
            {
                var domainIndex = email.LastIndexOf('@');
                if (domainIndex == -1)
                {
                    return email;
                }

                var localPart = email[..domainIndex];
                var domainPart = email[domainIndex..];
                var censoredLocalPart = localPart[..1] + new string('*', localPart.Length - 1);
                var censoredDomainPart = domainPart[..2] + new string('*', domainPart.Length - 2);

                return censoredLocalPart + censoredDomainPart;
            }

            private void SteamManager_OnInitialized() => SetIsSteamInitialized(true);

            private async void OnEnterBitCraftButtonClicked()
            {
                SetErrorMessage(string.Empty);
                SetIsAwaitingResponse(true);

                try
                {
#if BITCRAFT_PRODUCTION
                    var canSignInResponse = await ApiServerManager.CanSignIn(UserPrefs.AuthToken, Application.platform.ToString(), BuildVersion.StaticBuildNumber);
                    if (canSignInResponse.HasError)
                    {
                        SetIsAwaitingResponse(false);

                        if (canSignInResponse.ErrorMessage.StartsWith("Your game is out of date"))
                        {
                            using (ManagedContext.New())
                            {
                                UIState.ShowTakeover(new SimpleTakeover
                                {
                                    title = "Update required",
                                    message = canSignInResponse.ErrorMessage,
                                    critical = true,
                                    submitText = "Quit",
                                    submitAction = GameInitializer.Shared.Quit
                                });
                            }

                            return;
                        }

                        SetErrorMessage(canSignInResponse.ErrorMessage);
                        return;
                    }
#endif

                    var (authTicket, error) = await SteamManager.GetAuthTicket();
#if !UNITY_EDITOR
                    if (string.IsNullOrEmpty(authTicket))
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(error);
                        return;
                    }
#endif

                    var authenticateSteamResponse = await ApiServerManager.AuthenticateSteam(Props.email, authTicket);
                    if (authenticateSteamResponse.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(authenticateSteamResponse.ErrorMessage);
                        return;
                    }

                    var getGlobalModuleConnectionInfoResponse = await ApiServerManager.GetGlobalModuleConnectionInfo();
                    if (getGlobalModuleConnectionInfoResponse.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(getGlobalModuleConnectionInfoResponse.ErrorMessage);
                        return;
                    }

                    SpacetimeService.AuthToken = UserPrefs.AuthToken;

#if !BITCRAFT_PRODUCTION
                    if (!State.impersonateEmail.IsEmpty)
                    {
                        var impersonateResponse = await ApiServerManager.Impersonate(UserPrefs.AuthToken, State.impersonateEmail);
                        if (impersonateResponse.HasError)
                        {
                            SetIsAwaitingResponse(false);
                            SetErrorMessage(impersonateResponse.ErrorMessage);
                            return;
                        }

                        SpacetimeService.AuthToken = impersonateResponse.Result;
                    }
#endif

                    GameInitializer.Shared.InitGame(getGlobalModuleConnectionInfoResponse.Result.uri, getGlobalModuleConnectionInfoResponse.Result.name);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private void OnLogOutButtonClicked()
            {
                Props.logoutAction?.Invoke();
            }

            private void SetImpersonateEmail(string v) => SetImpersonateEmail((RishString)v);
        }

        [RishValueType]
        public struct LoggedInProps
        {
            public RishString email;

            [IgnoreComparison]
            public Action loadingScreenAction;

            [IgnoreComparison]
            public Action logoutAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct LoggedInState
        {
            public bool isAwaitingResponse;
            public RishString errorMessage;
            public bool isSteamInitialized;
            public RishString linkingToSteamText;

#if !BITCRAFT_PRODUCTION
            public RishString impersonateEmail;
#endif
        }
    }
}