using System;
using RishUI;
using Roots;
using Sappy;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class Login : RishElement<LoginProps, LoginState>, IPropsListener<LoginProps>
        {
            void IPropsListener<LoginProps>.PropsDidChange(LoginProps? prev)
            {
                if (!prev.HasValue)
                {
                    SetStatus(Props.status);
                }

                SetEmail(Props.email);
            }

            void IPropsListener<LoginProps>.PropsWillChange()
            {
            }

            protected override Element Render() => Image.Create(
                className: new ClassName
                {
                    "title-screen-login-screen-login-container",
                    "align-items-center"
                },
                spriteAddress: "UI/title-menu-container",
                children: new Children
                {
                    Image.Create(
                        className: "title-screen-login-screen-login-header",
                        spriteAddress: "UI/title-logo"),
                    Image.Create(
                        className: new ClassName
                        {
                            "title-screen-login-screen-login-divider",
                            "alpha-2"
                        },
                        spriteAddress: "UI/title-menu-header-divider"),
                    State.status switch
                    {
                        LoginStatus.EnterEmail => EnterEmail.Create(submitAction: Sappy.OnAccessCodeRequested),
                        LoginStatus.EnterAccessCode => EnterAccessCode.Create(
                            email: State.email,
                            overlayAction: Sappy.ShowOverlay,
                            backAction: Sappy.ToEnterEmail,
                            submitAction: Sappy.ToLoggedIn,
                            authenticateWithoutEmailAction: Sappy.OnAuthenticateWithoutEmail),
                        LoginStatus.LoggedIn => LoggedIn.Create(
                            email: State.email,
                            loadingScreenAction: Sappy.ShowLoadingScreen,
                            logoutAction: Sappy.OnLogoutButtonClicked,
                            overlayAction: Sappy.ShowOverlay),
                        _ => throw new ArgumentOutOfRangeException()
                    }
                });

            [SapTarget]
            private void OnAccessCodeRequested(string email)
            {
                SetStatus(LoginStatus.EnterAccessCode);
                SetEmail(email);
            }

            [SapTarget]
            private void OnLogoutButtonClicked()
            {
                ToEnterEmail();

                Props.logoutAction?.Invoke();
            }

            [SapTarget]
            private void ToEnterEmail() => SetStatus(LoginStatus.EnterEmail);

            [SapTarget]
            private void ToLoggedIn() {
                SetStatus(LoginStatus.LoggedIn);

                Props.emailChangeAction?.Invoke(State.email);
            }

            [SapTarget]
            private void ShowLoadingScreen() => Props.loadingScreenAction?.Invoke();

            [SapTarget]
            private void OnAuthenticateWithoutEmail(string email)
            {
                SetEmail(email);
                ToLoggedIn();

                Props.emailChangeAction?.Invoke(email);
            }

            [SapTarget]
            private void ShowOverlay(ModalOverlay modalOverlay) => Props.overlayAction?.Invoke(modalOverlay);
        }

        [RishValueType]
        public struct LoginProps
        {
            public LoginStatus status;
            public RishString email;

            [IgnoreComparison]
            public Action loadingScreenAction;

            [IgnoreComparison]
            public Action<RishString> emailChangeAction;

            [IgnoreComparison]
            public Action logoutAction;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;
        }

        [RishValueType]
        public struct LoginState
        {
            public LoginStatus status;
            public RishString email;
        }
    }
}