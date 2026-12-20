using System;
using System.Threading.Tasks;
using RishUI;
using Sappy;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class ChangeEmailOverlay : RishElement<ChangeEmailOverlayProps, ChangeEmailOverlayState>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "title-screen-overlay",
                    "p-4"
                },
                gap: 4,
                children: new Children
                {
                    H4.Create(
                        className: "text-center",
                        text: State.isSuccessful ? "Email updated successfully" : State.hasRequestedAccessCode ? "Check your email" : "Enter your email"),
                    RTL.Create(
                        details: RTLDetails.VeryComplex(),
                        size: RTL.Size.S600),
                    P.Create(
                        className: "text-center",
                        text: State.isSuccessful ? $"Your email address <style=highlight>{{0}}</style> is now linked to your BitCraft Online account.|~{State.email}" : State.hasRequestedAccessCode ? $"An access key was sent to <style=highlight>{{0}}</style>. Please check your email for an access code.|~{State.email}" : "Please enter the <style=highlight>email address</style> you want to link to your account.",
                        enableRichText: true),
                    !State.isSuccessful
                        ? TextInput.Create(
                            value: State.hasRequestedAccessCode ? State.accessCode : State.email,
                            displayValue: State.hasRequestedAccessCode ? "Enter Access Code" : "Enter email address",
                            displayValueIsPlaceholder: true,
                            alignment: TextAlignment.Center,
                            onChange: Sappy.OnTextInputChanged)
                        : Element.Null,
                    !State.isSuccessful && State.hasRequestedAccessCode
                        ? HStack.Create(
                            className: "justify-content-between",
                            children: new Children
                            {
                                P.Create(text: "Haven't received an email?"),
                                SmallButton.Create(
                                    type: SmallButton.Type.Secondary,
                                    label: "Resend Email",
                                    action: Sappy.OnResendEmailButtonClicked)
                            }
                        )
                        : Element.Null,
                    !State.isSuccessful && !State.errorMessage.IsEmpty
                        ? P.Create(
                            className: new ClassName
                            {
                                "text-center",
                                "text-red"
                            },
                            text: State.errorMessage)
                        : Element.Null,
                    State.isSuccessful
                        ? SmallButton.Create(
                            label: "Continue",
                            action: Sappy.OnContinueButtonClicked)
                        : HStack.Create(
                            gap: 2,
                            children: new Children
                            {
                                SmallButton.Create(
                                    className: "flex-basis-50",
                                    label: "Submit",
                                    disabled: State.isAwaitingResponse || (State.hasRequestedAccessCode && State.accessCode.IsEmpty) || (!State.hasRequestedAccessCode && State.email.IsEmpty),
                                    action: Sappy.OnSubmitButtonClicked),
                                SmallButton.Create(
                                    type: SmallButton.Type.Secondary,
                                    className: "flex-basis-50",
                                    label: "Cancel",
                                    disabled: State.isAwaitingResponse,
                                    action: Sappy.OnCancelButtonClicked),
                            })
                }
            );

            [SapTarget]
            private void OnTextInputChanged(string value)
            {
                if (State.hasRequestedAccessCode)
                {
                    SetAccessCode(value);
                    return;
                }

                SetEmail(value);
            }

            [SapTarget]
            private async void OnResendEmailButtonClicked()
            {
                SetIsAwaitingResponse(true);
                SetErrorMessage(string.Empty);
                SetAccessCode(string.Empty);

                try
                {
                    await RequestAccessCode();
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            [SapTarget]
            private async void OnSubmitButtonClicked()
            {
                SetIsAwaitingResponse(true);
                SetErrorMessage(string.Empty);

                try
                {
                    if (!State.hasRequestedAccessCode)
                    {
                        await RequestAccessCode();
                        return;
                    }

                    var (authTicket, error) = await SteamManager.GetAuthTicket();
                    if (string.IsNullOrEmpty(authTicket))
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(error);
                        return;
                    }

                    var changeEmailResponse = await ApiServerManager.ChangeEmail(State.email, State.accessCode, authTicket);
                    if (changeEmailResponse.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(changeEmailResponse.ErrorMessage);
                        return;
                    }

                    SetIsSuccessful(true);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private async Task RequestAccessCode()
            {
                var requestAccessCodeResponse = await ApiServerManager.RequestAccessCode(State.email);
                if (requestAccessCodeResponse.HasError)
                {
                    SetIsAwaitingResponse(false);
                    SetErrorMessage(requestAccessCodeResponse.ErrorMessage);
                    return;
                }

                SetIsAwaitingResponse(false);
                SetHasRequestedAccessCode(true);
            }

            [SapTarget]
            private void OnContinueButtonClicked() => Props.successAction?.Invoke(State.email);

            [SapTarget]
            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct ChangeEmailOverlayProps
        {
            [IgnoreComparison]
            public Action<RishString> successAction;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct ChangeEmailOverlayState
        {
            public bool isAwaitingResponse;
            public RishString errorMessage;
            public bool hasRequestedAccessCode;
            public RishString email;
            public RishString accessCode;
            public bool isSuccessful;
        }
    }
}