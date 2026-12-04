using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class LoginScreen : RishElement<LoginScreenProps, LoginScreenState>, IMountingListener
        {
            void IMountingListener.ElementDidMount()
            {
                UserPrefs.OnUserPrefsChanged += UpdateLoginScreenState;
                Config.OnActiveServerChanged += UpdateLoginScreenState;
            }

            void IMountingListener.ElementWillUnmount()
            {
                UserPrefs.OnUserPrefsChanged -= UpdateLoginScreenState;
                Config.OnActiveServerChanged -= UpdateLoginScreenState;
            }

            private void UpdateLoginScreenState()
            {
                // Auth tokens are stored per API server, so switching servers can change the login status.
                SetStatus(string.IsNullOrEmpty(UserPrefs.AuthToken) ? LoginStatus.EnterEmail : LoginStatus.LoggedIn);
            }

            protected override Element Render() => ScreenBackground.Create(
                className: "absolute-fill",
                children: Image.Create(
                    className: "absolute-fill",
                    spriteAddress: "UI/title-menu-overlay",
                    children: new Children
                    {
                        Div.Create(
                            className: new ClassName
                            {
                                "title-screen-login-screen-login",
                                "position-absolute"
                            },
                            children: Login.Create(
                                status: State.status,
                                email: State.email,
                                loadingScreenAction: SappyProps.LoadingScreenAction,
                                emailChangeAction: SappyState.SetEmail,
                                logoutAction: Sappy.OnLogout,
                                overlayAction: Sappy.ShowOverlay)),
                        HStack.Create(
                            className: new ClassName
                            {
                                "title-screen-login-screen-exit",
                                "position-absolute",
                                "align-items-center"
                            },
                            gap: 5,
                            children: new Children
                            {
                                UserPrefLanguageDropdown.Create(
                                    userPrefName: UserPrefs.Language.Name,
                                    minimal: true),
                                HStack.Create(
                                    className: "align-items-center",
                                    gap: 2,
                                    children: new Children
                                    {
                                        H5.Create(className: "text-sand", text: "Exit"),
                                        CloseButton.Create(color: CloseButton.Color.Paper, iconOverride: BasicIcons.Exit, action: Sappy.OnExitButtonClicked)
                                    })
                            }),
                        Div.Create(
                            className: new ClassName
                            {
                                "title-screen-login-screen-announcements",
                                "position-absolute"
                            },
                            children: new Children
                            {
                                Square.Create(
                                    className: new ClassName
                                    {
                                        "absolute-fill",
                                        "tint-wine--5",
                                        "m-n3"
                                    },
                                    radius: 2),
                                VStack.Create(
                                    gap: 5,
                                    children: new Children
                                    {
                                        Announcements.Create(),
                                        HavingTrouble.Create(),
                                        State.status == LoginStatus.LoggedIn
                                            ? ChangeEmail.Create(
                                                email: State.email,
                                                successAction: Sappy.OnSuccessfulEmailChange,
                                                overlayAction: Sappy.ShowOverlay)
                                            : Element.Null
                                    }
                                )
                            })
                    }));

            [SapTarget]
            private void OnSuccessfulEmailChange(RishString email)
            {
                var token = UserPrefs.AuthToken;
                UserPrefs.Email = email;
                // AuthToken pref key contains email
                UserPrefs.AuthToken = token;
                SetEmail(email);
            }

            [SapTarget]
            private void OnLogout()
            {
                UserPrefs.Email = string.Empty;
                UserPrefs.AuthToken = string.Empty;
            }

            [SapTarget]
            private void OnExitButtonClicked()
            {
                using (ManagedContext.New())
                {
                    ShowOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = ExitOverlay.Create(cancelAction: () => ShowOverlay(default))
                    });
                }
            }

            [SapTarget]
            private void ShowOverlay(ModalOverlay modalOverlay) => Props.onOverlay?.Invoke(modalOverlay);
        }

        [RishValueType]
        public struct LoginScreenProps
        {
            [IgnoreComparison]
            public Action loadingScreenAction;

            [IgnoreComparison]
            public Action<ModalOverlay> onOverlay;
        }

        [RishValueType]
        public struct LoginScreenState
        {
            public LoginStatus status;
            public RishString email;

            [Default]
            private static LoginScreenState Default => new()
            {
                status = string.IsNullOrEmpty(UserPrefs.AuthToken) ? LoginStatus.EnterEmail : LoginStatus.LoggedIn,
                email = UserPrefs.Email
            };
        }
    }
}