using System;
using RishUI;
using RishUI.MemoryManagement;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class EnterAccessCode : RishElement<EnterAccessCodeProps, EnterAccessCodeState>, IMountingListener
        {
            private uint _timerId;

            void IMountingListener.ElementDidMount()
            {
                _timerId = Timer.SetTimeout(15, ShowHavingTroubleButton);
            }

            void IMountingListener.ElementWillUnmount()
            {
                Timer.ClearInterval(_timerId);
            }

            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "p-7",
                    "text-center"
                },
                gap: 4,
                children: new Children
                {
                    HStack.Create(
                        className: "align-items-center",
                        gap: 3,
                        children: new Children
                        {
                            SmallButton.Create(
                                className: "chevron-left",
                                type: SmallButton.Type.Secondary,
                                icon: BasicIcons.ChevronLeft,
                                action: OnBackButtonClicked),
                            H3.Create(
                                className: new ClassName
                                {
                                    "w-100",
                                    "mr-5",
                                    "text-sand"
                                },
                                text: "Check your email"),
                        }),
                    Image.Create(
                        className: "alpha-2",
                        spriteAddress: "UI/title-menu-content-divider"),
                    P.Create(
                        text: $"An access code was sent to <style=highlight>{{0}}</style>. Please check your email for an access code.|~{Props.email}",
                        enableRichText: true),
                    VStack.Create(
                        gap: 2,
                        children: new Children
                        {
                            TextInput.Create(
                                value: State.accessCode,
                                displayValue: "Enter Access Code",
                                displayValueIsPlaceholder: true,
                                updateOnEveryKeystroke: true,
                                alignment: TextAlignment.Center,
                                onChange: SetAccessCode),
                            HStack.Create(
                                className: new ClassName
                                {
                                    "align-items-center",
                                    "justify-content-between"
                                },
                                children: new Children
                                {
                                    P.Create(text: "Haven't received an email?"),
                                    SmallButton.Create(
                                        type: SmallButton.Type.Secondary,
                                        label: "Resend email",
                                        action: OnResendEmailButtonClicked
                                    )
                                })
                        }),
                    !State.errorMessage.IsEmpty
                        ? P.Create(
                            className: "text-red",
                            text: State.errorMessage)
                        : Element.Null,
                    State.showHavingTroubleButton
                        ? SmallButton.Create(
                            type: SmallButton.Type.Secondary,
                            label: "Having Trouble?",
                            action: OnHavingTroubleButtonClicked)
                        : Element.Null,
                    LargeButton.Create(
                        type: LargeButton.Type.Secondary,
                        label: "Submit",
                        disabled: State.accessCode.IsEmpty || State.isAwaitingResponse,
                        action: OnSubmitButtonClicked)
                });

            private void OnBackButtonClicked() => Props.backAction?.Invoke();

            private async void OnResendEmailButtonClicked()
            {
                SetErrorMessage(string.Empty);
                SetIsAwaitingResponse(true);

                try
                {
                    var response = await ApiServerManager.RequestAccessCode(Props.email);
                    if (response.HasError)
                    {
                        SetErrorMessage(response.ErrorMessage);
                    }

                    SetIsAwaitingResponse(false);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private void ShowOverlay(ModalOverlay modalOverlay) => Props.overlayAction?.Invoke(modalOverlay);

            private void HideOverlay() => ShowOverlay(default);

            private async void OnSubmitButtonClicked()
            {
                SetErrorMessage(string.Empty);
                SetIsAwaitingResponse(true);

                try
                {
                    var response = await ApiServerManager.Authenticate(Props.email, State.accessCode);
                    if (response.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(response.ErrorMessage);
                        return;
                    }

                    UserPrefs.Email = Props.email; //AuthTokenKey relies on this value, so set this first
                    UserPrefs.AuthToken = response.Result;
                    Props.submitAction?.Invoke();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private void OnHavingTroubleButtonClicked()
            {
                using (ManagedContext.New())
                {
                    ShowOverlay(new ModalOverlay
                    {
                        border = RTLDetails.Simple(),
                        content = TroubleWithEmailAuthenticationOverlay.Create(
                            confirmAction: AuthenticateWithoutEmail,
                            cancelAction: HideOverlay
                        )
                    });
                }
            }

            private async void AuthenticateWithoutEmail()
            {
                try
                {
                    var (authTicket, error) = await SteamManager.GetAuthTicket();
                    if (string.IsNullOrEmpty(authTicket))
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(error);
                        return;
                    }

                    var response = await ApiServerManager.AuthenticateWithoutEmail(authTicket);
                    if (response.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(response.ErrorMessage);
                        return;
                    }

                    var email = SteamManager.GetSteamId().ToString();
                    UserPrefs.Email = email; //AuthTokenKey relies on this value, so set this first
                    UserPrefs.AuthToken = response.Result;

                    HideOverlay();
                    Props.authenticateWithoutEmailAction?.Invoke(email);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private void SetAccessCode(string v) => SetAccessCode((RishString)v);

            private void ShowHavingTroubleButton() => SetShowHavingTroubleButton(true);
        }

        [RishValueType]
        public struct EnterAccessCodeProps
        {
            public RishString email;

            [IgnoreComparison]
            public Action<ModalOverlay> overlayAction;

            [IgnoreComparison]
            public Action backAction;

            [IgnoreComparison]
            public Action submitAction;

            [IgnoreComparison]
            public Action<string> authenticateWithoutEmailAction;
        }

        [RishValueType]
        public struct EnterAccessCodeState
        {
            public bool isAwaitingResponse;
            public RishString accessCode;
            public RishString errorMessage;
            public bool showHavingTroubleButton;
        }
    }
}