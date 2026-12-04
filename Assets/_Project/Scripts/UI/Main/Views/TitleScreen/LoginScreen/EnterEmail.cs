using System;
using RishUI;
using Roots;
using UnityEngine;

namespace BitCraft.UI.Randy
{
    public partial class TitleScreen
    {
        public partial class EnterEmail : RishElement<EnterEmailProps, EnterEmailState>
        {
            protected override Element Render() => VStack.Create(
                className: new ClassName
                {
                    "p-7",
                    "text-center"
                },
                gap: 4,
                children: new Children
                {
                    H3.Create(
                        className: "text-sand",
                        text: "Enter your email"),
                    Image.Create(
                        className: "alpha-2",
                        spriteAddress: "UI/title-menu-content-divider"),
                    HStack.Create(
                        className: new ClassName
                        {
                            "align-self-center",
                            "align-items-center"
                        },
                        gap: 2,
                        children: new Children
                        {
                            P.Create(text: "Please enter your email address to receive an access code."),
                            SimpleInfo.Create(text: "We use this email to link game accounts to www.bitcraftonline.com website accounts. If you purchase hexite shards or have other rewards, these will persist between world wipes and the email allows us to grant them to you in game when you log in."),
                        }
                    ),
                    TextInput.Create(
                        value: State.email,
                        displayValue: "Enter Email Address",
                        displayValueIsPlaceholder: true,
                        updateOnEveryKeystroke: true,
                        alignment: TextAlignment.Center,
                        onChange: SetEmail),
                    HStack.Create(
                        className: "align-items-center",
                        gap: 2,
                        children: new Children
                        {
                            Toggle.Create(
                                on: State.hasAcceptedTerms,
                                action: SetHasAcceptedTerms),
                            P.Create(
                                className: "pointer-detection",
                                text: "I agree to the BitCraft <a href=https://bitcraftonline.com/eula><style=link>Terms and Conditions</style></a> and <a href=https://bitcraftonline.com/privacy><style=link>Privacy Policy</style></a>",
                                enableRichText: true)
                        }),
                    !State.errorMessage.IsEmpty
                        ? P.Create(
                            className: "text-red",
                            text: State.errorMessage)
                        : Element.Null,
                    LargeButton.Create(
                        type: LargeButton.Type.Secondary,
                        label: "Submit",
                        disabled: !State.hasAcceptedTerms || State.email.IsEmpty || State.isAwaitingResponse,
                        action: OnSubmitButtonClicked),
#if !BITCRAFT_PRODUCTION
                    ServerPicker.Create(),
                    APIServerInfo.Create(),
#endif
                });

            private async void OnSubmitButtonClicked()
            {
                SetErrorMessage(string.Empty);
                SetIsAwaitingResponse(true);

                try
                {
                    var response = await ApiServerManager.RequestAccessCode(State.email);
                    if (response.HasError)
                    {
                        SetIsAwaitingResponse(false);
                        SetErrorMessage(response.ErrorMessage);
                        return;
                    }

                    Props.submitAction?.Invoke(State.email);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception);
                    SetErrorMessage(exception.ToString());
                }
            }

            private void SetEmail(string v) => SetEmail((RishString)v);
        }

        [RishValueType]
        public struct EnterEmailProps
        {
            [IgnoreComparison]
            public Action<string> submitAction;
        }

        [RishValueType]
        public struct EnterEmailState
        {
            public bool hasAcceptedTerms;
            public bool isAwaitingResponse;
            public RishString email;
            public RishString errorMessage;
        }
    }
}