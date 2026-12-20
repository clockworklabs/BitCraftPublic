using System;
using System.Linq;
using System.Text.RegularExpressions;
using BitCraft.Spacetime;
using RishUI;
using Roots;

namespace BitCraft.UI.Randy
{
    public partial class PlayerUsernameModal
    {
        public partial class Content : RishElement<NoProps, ContentState>, IMountingListener
        {
            private const int MinLength = 2;
            private const int MaxLength = 16;
            private static readonly Regex Regex = new("^[A-Za-zÀ-ÖØ-öø-ÿ0-9]+$"); //Allows letters numbers and diacritics
            private Global.SubscriptionHandle subscription;

            void IMountingListener.ElementDidMount()
            {
                SpacetimeService.global.Reducers.OnPlayerSetName += Reducers_OnPlayerSetName;
                SubscribeToPreviousName();
            }
            void IMountingListener.ElementWillUnmount()
            {
                SpacetimeService.global.Reducers.OnPlayerSetName -= Reducers_OnPlayerSetName;
                if (subscription != null && subscription.IsActive)
                {
                    subscription.Unsubscribe();
                }
            }

            private void SubscribeToPreviousName()
            {
                if (subscription != null && subscription.IsActive)
                {
                    subscription.Unsubscribe();
                }

                // Note: OnSubscribed() won't be called if this subscription returns no row.
                subscription = SpacetimeService.global.SubscriptionBuilder().OnError(OnSubscriptionError).OnApplied(OnSubscribed).Subscribe(new[]
                {
                    $"SELECT * FROM previous_username",
                });

            }

            private void OnSubscriptionError(Global.ErrorContext context, Exception exception)
            {
                Log.Info(exception);
            }

            private void OnSubscribed(Global.SubscriptionEventContext context)
            {
                var previousName = context.Db.PreviousUsername.Iter().FirstOrDefault();
                if (previousName != null)
                {
                    SetUsername(previousName.Name);
                }
                subscription.Unsubscribe();
            }


            protected override Element Render() => Form.Create(
                content: VStack.Create(
                    className: "text-center",
                    gap: 3,
                    children: State.isConfirming
                        ? new Children
                        {
                            VStack.Create(
                                className: new ClassName
                                {
                                    "confirm-name-vstack",
                                    "justify-content-center"
                                },
                                gap: 2,
                                children: new Children
                                {
                                    H4.Create(text: State.username),
                                    P.Create(
                                        enableRichText: true,
                                        text: ProfanityFilter.Censor(State.username) == State.username
                                            ? "Is that correct?"
                                            : "<style=red>Warning</style>. Our filter detected a profanity in your username. If you set it, it may be censored for other players.")
                                }),
                            HStack.Create(
                                gap: 2,
                                children: new Children
                                {
                                    LargeButton.Create(
                                        className: "flex-basis-50",
                                        label: "Submit",
                                        icon: BasicIcons.Check,
                                        autoFocus: true,
                                        submitsForm: true,
                                        action: OnConfirm),
                                    LargeButton.Create(
                                        className: "flex-basis-50",
                                        label: "Cancel",
                                        type: LargeButton.Type.Secondary,
                                        action: OnCancel)
                                })
                        }
                        : new Children
                        {
                            H6.Create(text: "What is the name of your character?"),
                            HStack.Create(
                                className: "align-items-center",
                                gap: 2,
                                children: new Children
                                {
                                    TextInput.Create(
                                        className: "flex-grow-1",
                                        value: State.username,
                                        onChange: SetUsername,
                                        autoFocus: true,
                                        maxLength: MaxLength,
                                        updateOnEveryKeystroke: true,
                                        invalid: !HasValidLength(State.username) || !HasValidCharacters(State.username)),
                                    Info.Create(
                                        tooltipContent: VStack.Create(
                                            className: "align-items-start",
                                            gap: 2,
                                            children: new Children
                                            {
                                                P.Create(
                                                    className: !HasValidLength(State.username) ? "text-red" : string.Empty,
                                                    text: $"Must be between {{0}} and {{1}} characters long.|~{MinLength}|~{MaxLength}"),
                                                P.Create(
                                                    className: !HasValidCharacters(State.username) ? "text-red" : string.Empty,
                                                    text: "Must not contain spaces or symbols.")
                                            }),
                                        side: Info.TooltipSide.Right)
                                }),
                            LargeButton.Create(
                                label: "Submit",
                                icon: BasicIcons.Check,
                                disabled: !HasValidLength(State.username) || !HasValidCharacters(State.username),
                                submitsForm: true,
                                action: ShowConfirmPage)
                        }));

            private void ShowConfirmPage() => SetIsConfirming(true);

            private void OnCancel() => SetIsConfirming(false);

            private static bool HasValidLength(string username) => username.Length >= MinLength && username.Length <= MaxLength;

            private static bool HasValidCharacters(string username) => string.IsNullOrEmpty(username) || Regex.IsMatch(username);

            private void OnConfirm() => RequestManager.Shared.PlayerSetUsername(State.username);

            private void Reducers_OnPlayerSetName(Global.ReducerEventContext ctx, Global.PlayerSetNameRequest request)
            {
                if (ctx.Event.CallerIdentity != SpacetimeService.global.Identity || ctx.Event.Status is not SpacetimeDB.Status.Failed(var error))
                {
                    return;
                }

                UIState.ShowBannerNotification(error, NotificationSeverity.ReducerError);
                OnCancel();
            }

            private void SetUsername(string v) => SetUsername((RishString)v);
        }

        [RishValueType]
        public struct ContentState
        {
            public bool isConfirming;
            public RishString username;
        }
    }
}