using System;
using System.Text.RegularExpressions;
using RishUI;

namespace BitCraft.UI.Randy
{
    public partial class HexiteExchange
    {
        public partial class CharacterRenameConfirmationOverlay : RishElement<CharacterRenameConfirmationOverlayProps, CharacterRenameConfirmationOverlayState>
        {
            private const int MinLength = 2;
            private const int MaxLength = 16;
            private static readonly Regex Regex = new("^[A-Za-zÀ-ÖØ-öø-ÿ0-9]+$"); //Allows letters numbers and diacritics

            protected override Element Render() => PurchaseConfirmationOverlay.Create(
                listing: Props.listing,
                additionalContent: VStack.Create(
                    className: "justify-content-center",
                    gap: 2,
                    children: new Children
                    {
                        HStack.Create(
                            className: "align-items-center",
                            gap: 2,
                            children: new Children
                            {
                                TextInput.Create(
                                    className: "flex-grow-1",
                                    value: State.username,
                                    displayValue: "New character name",
                                    displayValueIsPlaceholder: true,
                                    onChange: SetUsername,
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
                        ProfanityFilter.Censor(State.username) != State.username
                            ? P.Create(
                                className: "text-red",
                                text: "Our filter detected a profanity in your username. If you set it, it may be censored for other players.")
                            : Element.Null
                    }),
                isConfirmDisabled: !HasValidLength(State.username) || !HasValidCharacters(State.username),
                confirmAction: OnConfirmButtonClicked,
                cancelAction: OnCancelButtonClicked
            );

            private static bool HasValidLength(string username) => username.Length >= MinLength && username.Length <= MaxLength;

            private static bool HasValidCharacters(string username) => string.IsNullOrEmpty(username) || Regex.IsMatch(username);

            private void SetUsername(string v) => SetUsername((RishString)v);

            private void OnConfirmButtonClicked()
            {
                SpacetimeService.global.Reducers.PurchaseCharacterRename(Props.listing.id, State.username);
                Props.confirmAction?.Invoke();
            }

            private void OnCancelButtonClicked() => Props.cancelAction?.Invoke();
        }

        [RishValueType]
        public struct CharacterRenameConfirmationOverlayProps
        {
            public HexiteExchange.ListingInfo listing;
            public Element additionalContent;

            [IgnoreComparison]
            public Action confirmAction;

            [IgnoreComparison]
            public Action cancelAction;
        }

        [RishValueType]
        public struct CharacterRenameConfirmationOverlayState
        {
            public RishString username;
        }
    }
}